using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Soneta.Business;
using Soneta.Business.UI;
using Soneta.Core;
using Soneta.Core.DbTuples;
using Soneta.CRM;
using Soneta.Kasa;
using Soneta.Types;
using Soneta.Workflow.Dms;

[assembly: Worker(typeof(agemit.Lech.Workflow.KSeFPlikUtworzFVZWorker), typeof(Soneta.Core.KSeFPlik))]
namespace agemit.Lech.Workflow
{
	public class KSeFPlikUtworzFVZWorker
	{
		private const string DMS_DEF_NAME = "Dokument KSeF";
		private const string DMS_REGISTER_NAME = "Przychodzące KSeF";
		private const string TUPLE_MODULE = "BasicDocs";
		private const string TUPLE_NAME = "Faktura zakupu";
		private const string F_PLIK_KSEF = "PlikKSeF";
		private const string F_NUMER_DOK = "NumerDokumentu";
		private const string F_ODP = "Odpowiedzialny";
		private const string F_KOREKTA = "Korekta";
		private const string F_DATA_KONTR = "DataKontrahenta";
		private const string F_TERMIN_KONTR = "TerminKontrahenta";
		private const string F_UTWORZONO_FZ = "Utworzono_FZ";
		private const string F_RACHUNEK_PODMIOTU = "RachunekPodmiotu";
		private const string F_DATA_DOSTAWY = "DataDostawy";
		private const string F_SPOSOB_ZAPLATY = "SposobZaplaty";

		[Context]
		public Session Session { get; set; }

		[Context]
		public Soneta.Core.KSeFPlik KSeFPlik { get; set; }

		[Context]
		public Soneta.Core.KSeFPlik[] KSeFPliki { get; set; }

		[Context]
		public Context UIContext { get; set; }

		[Action("Generuj fakturę zakupu (FVZ)",
			Target = ActionTarget.ToolbarWithText | ActionTarget.Menu,
			Mode = ActionMode.SingleSession,
			Priority = 10)]
		public BasicDocument UtworzFVZ()
		{
			var sources = GetSources();
			if (sources.Count == 0)
				return null;

			BasicDocument first = null;
			foreach (var src in sources)
			{
				var created = CreateFvzFromKsef(src);
				if (first == null) first = created;
			}
			return first;
		}

		public bool IsEnabledUtworzFVZ() => GetSources().Count > 0;

		private BasicDocument CreateFvzFromKsef(Soneta.Core.KSeFPlik ksefFile)
		{
			if (ksefFile == null) return null;

			var session = Session;
			var dmsModule = DmsModule.GetInstance(session);
			var crmModule = CRMModule.GetInstance(session);
			var coreModule = CoreModule.GetInstance(session);
			var kasaModule = KasaModule.GetInstance(session);

			var definition = dmsModule.BasicDocDefs.ByName[DMS_DEF_NAME];
			var register = dmsModule.Registers.ByName[DMS_REGISTER_NAME];
			var tuples = coreModule.TuplesDefs;
			var tupleFvz = tuples.WgNazwa[TUPLE_MODULE, TUPLE_NAME];

			if (tupleFvz == null)
				throw new Exception($"Nie znaleziono DbTuple: {TUPLE_MODULE}/{TUPLE_NAME}");

			var xmlText = SafeGetString(ksefFile, "FormattedXml")
					   ?? SafeGetString(ksefFile, "Xml")
					   ?? SafeGetString(ksefFile, "XML")
					   ?? SafeGetString(ksefFile, "ContentXml")
					   ?? SafeGetString(ksefFile, "RawXml");

			ParsedKsef parsed = null;
			if (!string.IsNullOrWhiteSpace(xmlText))
				parsed = ParseKsefXml(xmlText);

			DateTime? issueDt = parsed?.P1_IssueDate;

			DateTime receiptDt =
				SafeGetDateTime(ksefFile, "DateOfReceipt")
			 ?? SafeGetDateTime(ksefFile, "DataPobrania")
			 ?? SafeGetDateTime(ksefFile, "DownloadedAt")
			 ?? DateTime.Today;

			DateTime? dueDt = parsed?.PaymentDueDate;

			using (var tran = session.Logout(true))
			{
				var basicDoc = session.AddRow(new BasicDocument(definition, register));
				basicDoc.DocumentType = tupleFvz;

				try { basicDoc.DbTuple.RelacjaPodstawowa = basicDoc; } catch { }

				SafeSetField(basicDoc.DbTuple, F_PLIK_KSEF, ksefFile);

				if (parsed != null && !string.IsNullOrWhiteSpace(parsed.P2_Number))
					SafeSetFieldIfEmpty(basicDoc.DbTuple, F_NUMER_DOK, parsed.P2_Number);

				if (issueDt.HasValue)
					basicDoc.DateOfDocument = new Date(issueDt.Value);

				if (dueDt.HasValue)
				{
					var baseDate = issueDt ?? receiptDt;
					var days = (int)(dueDt.Value.Date - baseDate.Date).TotalDays;
					if (days < 0) days = 0;
					SafeSetField(basicDoc.DbTuple, F_DATA_KONTR, new Date(dueDt.Value));
					SafeSetField(basicDoc.DbTuple, F_TERMIN_KONTR, days);
				}

				var isCorr = SafeGetBool(ksefFile, "IsCorrectiveDocument")
						  ?? SafeGetBool(ksefFile, "Korekta")
						  ?? SafeGetBool(ksefFile, "IsKorekta");
				if (isCorr.HasValue)
					SafeSetField(basicDoc.DbTuple, F_KOREKTA, isCorr.Value);

				Kontrahent kontrahent = null;
				if (parsed != null)
				{
					if (!string.IsNullOrWhiteSpace(parsed.Podmiot1Nip))
						kontrahent = FindKontrahent(crmModule, parsed.Podmiot1Nip);
					if (kontrahent == null && !string.IsNullOrWhiteSpace(parsed.Podmiot2Nip))
						kontrahent = FindKontrahent(crmModule, parsed.Podmiot2Nip);
					if (kontrahent != null)
						basicDoc.BusinessEntity = kontrahent;
				}

				DateTime? dataWplywu = parsed?.DataWplywu;
				if (dataWplywu.HasValue)
					basicDoc.Date = new Date(dataWplywu.Value);

				if (kontrahent != null && parsed != null && !string.IsNullOrWhiteSpace(parsed.NrRB))
				{
					var rachunek = FindOrCreateRachunekBankowy(session, crmModule, kontrahent, parsed.NrRB);
					if (rachunek != null)
					{
						SafeSetField(basicDoc.DbTuple, F_RACHUNEK_PODMIOTU, rachunek);
					}
				}

				var opObj = TryGetLoggedOperator(session);
				if (opObj != null)
				{
					SafeSetField(basicDoc.DbTuple, F_ODP, opObj);
				}

				if (parsed != null && parsed.DataDostawy.HasValue)
				{
					SafeSetField(basicDoc.DbTuple, F_DATA_DOSTAWY, new Date(parsed.DataDostawy.Value));
				}

				if (parsed != null && parsed.DataZaplaty.HasValue)
				{
					var baseDate = issueDt ?? receiptDt;
					var days = (int)(parsed.DataZaplaty.Value.Date - baseDate.Date).TotalDays;
					if (days < 0) days = 0;
					SafeSetField(basicDoc.DbTuple, F_DATA_KONTR, new Date(parsed.DataZaplaty.Value));
					SafeSetField(basicDoc.DbTuple, F_TERMIN_KONTR, days);
				}

				try
				{
					var sposobZaplaty = kasaModule.SposobyZaplaty.WgNazwy["Przelew"];
					if (sposobZaplaty != null)
						SafeSetField(basicDoc.DbTuple, F_SPOSOB_ZAPLATY, sposobZaplaty);
				}
				catch { }

				if (parsed != null && parsed.VatSummaries != null && parsed.VatSummaries.Count > 0)
				{
					AddVatElements(coreModule, basicDoc.DbTuple, parsed.VatSummaries);
				}

				try { ksefFile.Features[F_UTWORZONO_FZ] = true; } catch { }

				tran.CommitUI();
				return basicDoc;
			}
		}
		private void AddVatElements(CoreModule coreModule, DbTuple dbTuple, List<VatSummary> list)
		{
			DbTupleFieldDefinition fieldDef = null;
			try
			{
				var runtimeDef = dbTuple.Definicja as Soneta.Business.Runtime.IRuntimeRowDefinition;
				if (runtimeDef != null)
					fieldDef = runtimeDef.FieldByName("ElementyVat") as DbTupleFieldDefinition;
			}
			catch { return; }

			if (fieldDef == null) return;

			foreach (var s in list)
			{
				int stawkaInt = s.RatePercent ?? 23;

				var defStawki = FindDefinicjaStawkiVat(coreModule, stawkaInt);

				if (defStawki == null)
				{
					try
					{
						foreach (DefinicjaStawkiVat dsv in coreModule.DefStawekVat) { defStawki = dsv; break; }
					}
					catch { }
				}

				if (defStawki == null) continue;

				var rel = new DbTupleRel(dbTuple, fieldDef);
				coreModule.TuplesRelations.AddRow(rel);

				rel.Host = defStawki;

				rel.Features["Netto"] = new Currency(s.Netto);
				rel.Features["Vat"] = new Currency(s.Vat);
				rel.Features["Brutto"] = new Currency(s.Brutto);

			}
		}
		private void AddSingleElementVat(CoreModule coreModule, DbTuple dbTuple, decimal netto, decimal vat, decimal brutto)
		{
			DbTupleFieldDefinition fieldDef = null;
			try
			{
				var runtimeDef = dbTuple.Definicja as Soneta.Business.Runtime.IRuntimeRowDefinition;
				if (runtimeDef != null)
				{
					fieldDef = runtimeDef.FieldByName("ElementyVat") as DbTupleFieldDefinition;
				}
			}
			catch
			{
				return;
			}

			if (fieldDef == null)
				return;

			int stawkaInt = 23;
			if (netto != 0)
			{
				decimal stawkaCalc = (vat / netto) * 100m;
				stawkaInt = (int)Math.Round(stawkaCalc);
			}
			else if (vat == 0)
			{
				stawkaInt = 0;
			}

			DefinicjaStawkiVat defStawki = FindDefinicjaStawkiVat(coreModule, stawkaInt);

			if (defStawki == null)
			{
				try
				{
					foreach (DefinicjaStawkiVat dsv in coreModule.DefStawekVat)
					{
						defStawki = dsv;
						break;
					}
				}
				catch { }
			}

			if (defStawki == null)
				return;

			var rel = new DbTupleRel(dbTuple, fieldDef);
			coreModule.TuplesRelations.AddRow(rel);

			rel.Host = defStawki;

			rel.Features["Netto"] = new Currency(netto);
			rel.Features["Vat"] = new Currency(vat);
			rel.Features["Brutto"] = new Currency(brutto);
		}

		private RachunekBankowyPodmiotu FindOrCreateRachunekBankowy(Session session, CRMModule crmModule, Kontrahent kontrahent, string nrRachunku)
		{
			if (kontrahent == null || string.IsNullOrWhiteSpace(nrRachunku))
				return null;

			string nrNormalized = nrRachunku.Replace(" ", "").Replace("-", "").Trim();

			try
			{
				foreach (RachunekBankowyPodmiotu rb in kontrahent.Rachunki)
				{
					string rbNumer = null;

					try
					{
						rbNumer = rb.Rachunek?.Numer?.ToPlain();
					}
					catch { }

					if (string.IsNullOrEmpty(rbNumer))
					{
						try
						{
							rbNumer = rb.Rachunek?.Numer?.ToString()?.Replace(" ", "").Replace("-", "").Trim();
						}
						catch { }
					}

					if (!string.IsNullOrEmpty(rbNumer) && rbNumer == nrNormalized)
					{
						return rb;
					}
				}
			}
			catch { }

			try
			{
				var kasaModule = KasaModule.GetInstance(session);

				var nowyRachunek = new RachunekBankowyKontrahenta(kontrahent);
				kasaModule.RachBankPodmiot.AddRow(nowyRachunek);

				nowyRachunek.Rachunek.Numer.Pełny = nrRachunku;

				return nowyRachunek;
			}
			catch
			{
				return null;
			}
		}

		private DefinicjaStawkiVat FindDefinicjaStawkiVat(CoreModule coreModule, int stawka)
		{
			try
			{
				var def = coreModule.DefStawekVat.WgKodu[stawka.ToString() + "%"];
				if (def != null) return def;
			}
			catch { }

			try
			{
				var def = coreModule.DefStawekVat.WgKodu[stawka.ToString()];
				if (def != null) return def;
			}
			catch { }

			try
			{
				foreach (DefinicjaStawkiVat dsv in coreModule.DefStawekVat)
				{
					if ((int)(decimal)dsv.Stawka.Procent == stawka)
						return dsv;
				}
			}
			catch { }

			if (stawka == 0)
			{
				try { var def = coreModule.DefStawekVat.WgKodu["ZW"]; if (def != null) return def; } catch { }
				try { var def = coreModule.DefStawekVat.WgKodu["NP"]; if (def != null) return def; } catch { }
				try { var def = coreModule.DefStawekVat.WgKodu["OO"]; if (def != null) return def; } catch { }
			}

			return null;
		}

		private Kontrahent FindKontrahent(CRMModule crmModule, string nip)
		{
			if (string.IsNullOrWhiteSpace(nip))
				return null;

			nip = nip.Replace("-", "").Replace(" ", "").Trim();

			try
			{
				foreach (Kontrahent k in crmModule.Kontrahenci.WgNIP[nip])
					return k;
			}
			catch { }

			return null;
		}

		private List<Soneta.Core.KSeFPlik> GetSources()
		{
			var list = new List<Soneta.Core.KSeFPlik>();
			if (KSeFPliki != null && KSeFPliki.Length > 0)
				list.AddRange(KSeFPliki.Where(x => x != null));
			else if (KSeFPlik != null)
				list.Add(KSeFPlik);
			return list;
		}

		#region Parsing XML KSeF

		private sealed class ParsedKsef
		{
			public string P2_Number;
			public DateTime? P1_IssueDate;
			public DateTime DataWplywu;
			public DateTime? PaymentDueDate;
			public DateTime? DataDostawy;
			public DateTime? DataZaplaty;
			public string Podmiot1Nip;
			public string Podmiot2Nip;
			public string NrRB;

			public List<VatSummary> VatSummaries = new List<VatSummary>();
			public decimal SumaBruttoTotal;
		}

		private sealed class VatSummary
		{
			public int Index;
			public decimal Netto;
			public decimal Vat;
			public decimal Brutto;
			public int? RatePercent;
		}

		private static ParsedKsef ParseKsefXml(string xml)
		{
			var r = new ParsedKsef();
			try
			{
				var doc = XDocument.Parse(xml);

				r.P2_Number = GetValue(doc, "P_2");

				var p1 = GetValue(doc, "P_1");
				if (!string.IsNullOrWhiteSpace(p1) && DateTime.TryParse(p1, out var dtP1))
					r.P1_IssueDate = dtP1.Date;

				var pDataWplywu = GetValue(doc, "DataWytworzeniaFa");
				if (!string.IsNullOrWhiteSpace(pDataWplywu) && DateTime.TryParse(pDataWplywu, out var dtPDataW))
					r.DataWplywu = dtPDataW.Date;

				var p6 = GetValue(doc, "P_6");
				if (!string.IsNullOrWhiteSpace(p6) && DateTime.TryParse(p6, out var dtP6))
					r.DataDostawy = dtP6.Date;

				if (!r.DataDostawy.HasValue)
				{
					var p6Do = GetValue(doc, "P_6_Do");
					if (!string.IsNullOrWhiteSpace(p6Do) && DateTime.TryParse(p6Do, out var dtP6Do))
						r.DataDostawy = dtP6Do.Date;
				}

				var dataZaplaty = GetValue(doc, "DataZaplaty");
				if (!string.IsNullOrWhiteSpace(dataZaplaty) && DateTime.TryParse(dataZaplaty, out var dtZaplaty))
					r.DataZaplaty = dtZaplaty.Date;

				var pod1 = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Podmiot1");
				if (pod1 != null)
					r.Podmiot1Nip = GetValue(pod1, "NIP");

				var pod2 = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Podmiot2");
				if (pod2 != null)
					r.Podmiot2Nip = GetValue(pod2, "NIP");

				foreach (var tp in doc.Descendants().Where(e => e.Name.LocalName == "TerminPlatnosci"))
				{
					var term = GetValue(tp, "Termin");
					if (!string.IsNullOrWhiteSpace(term) && DateTime.TryParse(term, out var due))
					{
						r.PaymentDueDate = due.Date;
						break;
					}
				}
				if (!r.PaymentDueDate.HasValue)
				{
					var termGlobal = GetValue(doc, "Termin");
					if (!string.IsNullOrWhiteSpace(termGlobal) && DateTime.TryParse(termGlobal, out var dueGlobal))
						r.PaymentDueDate = dueGlobal.Date;
				}

				foreach (var rb in doc.Descendants().Where(e => e.Name.LocalName == "RachunekBankowy"))
				{
					var nrRb = GetValue(rb, "NrRB");
					if (!string.IsNullOrWhiteSpace(nrRb))
					{
						r.NrRB = nrRb;
						break;
					}
				}
				if (string.IsNullOrWhiteSpace(r.NrRB))
					r.NrRB = GetValue(doc, "NrRB");

				for (int i = 1; i <= 9; i++)
				{
					var p13 = GetValue(doc, $"P_13_{i}");
					var p14 = GetValue(doc, $"P_14_{i}");

					decimal netto = string.IsNullOrWhiteSpace(p13) ? 0m : ParseDecimal(p13);
					decimal vat = string.IsNullOrWhiteSpace(p14) ? 0m : ParseDecimal(p14);

					if (netto == 0m && vat == 0m)
						continue;

					var s = new VatSummary
					{
						Index = i,
						Netto = netto,
						Vat = vat,
						Brutto = netto + vat,
						RatePercent = ResolveRatePercent(i, netto, vat)
					};

					r.VatSummaries.Add(s);
				}

				AddZeroNetto(doc, r, "P_13_6_1");
				AddZeroNetto(doc, r, "P_13_6_2");
				AddZeroNetto(doc, r, "P_13_6_3");

				var p15 = GetValue(doc, "P_15");
				if (!string.IsNullOrWhiteSpace(p15))
					r.SumaBruttoTotal = ParseDecimal(p15);
			}
			catch { }

			return r;
		}

		private static void AddZeroNetto(XDocument doc, ParsedKsef r, string fieldName)
		{
			var val = GetValue(doc, fieldName);
			if (string.IsNullOrWhiteSpace(val))
				return;

			var netto = ParseDecimal(val);
			if (netto == 0m)
				return;

			r.VatSummaries.Add(new VatSummary
			{
				Index = 0,
				Netto = netto,
				Vat = 0m,
				Brutto = netto,
				RatePercent = 0

			});
		}
		private static int ResolveRatePercent(int index, decimal netto, decimal vat)
		{

			if (netto != 0m)
			{
				var calc = (vat / netto) * 100m;
				var rounded = (int)Math.Round(calc, MidpointRounding.AwayFromZero);

				if (rounded == 7 || rounded == 8 || rounded == 5 || rounded == 4 || rounded == 0 || rounded == 23)
					return rounded;

				return rounded;
			}

			if (vat == 0m) return 0;

			switch (index)
			{
				case 1: return 23;
				case 2: return 8;
				case 3: return 5;
				case 4: return 4;
				default: return 0;
			}
		}
		private static string GetValue(XContainer container, string localName)
		{
			var elem = container.Descendants().FirstOrDefault(e => e.Name.LocalName == localName);
			return elem?.Value;
		}

		private static decimal ParseDecimal(string value)
		{
			if (string.IsNullOrWhiteSpace(value))
				return 0;

			value = value.Trim().Replace(",", ".").Replace(" ", "");

			if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
				return result;

			return 0;
		}

		#endregion

		#region Helper methods

		private static object TryGetLoggedOperator(Session session)
		{
			try { return session?.Login?.Operator; }
			catch { return null; }
		}

		private static void SafeSetField(DbTuple dbTuple, string fieldName, object value)
		{
			try { dbTuple.Fields[fieldName] = value; } catch { }
		}

		private static void SafeSetFieldIfEmpty(DbTuple dbTuple, string fieldName, object value)
		{
			try
			{
				var cur = dbTuple.Fields[fieldName];
				if (cur == null || (cur is string s && s.Length == 0))
					dbTuple.Fields[fieldName] = value;
			}
			catch { }
		}

		private static string SafeGetString(object obj, string propName)
		{
			try
			{
				var pi = obj.GetType().GetProperty(propName);
				return pi?.GetValue(obj, null)?.ToString();
			}
			catch { return null; }
		}

		private static DateTime? SafeGetDateTime(object obj, string propName)
		{
			try
			{
				var pi = obj.GetType().GetProperty(propName);
				var v = pi?.GetValue(obj, null);
				if (v == null) return null;
				if (v is DateTime dt) return dt;
				if (DateTime.TryParse(v.ToString(), out var dt2)) return dt2;
				return null;
			}
			catch { return null; }
		}

		private static bool? SafeGetBool(object obj, string propName)
		{
			try
			{
				var pi = obj.GetType().GetProperty(propName);
				var v = pi?.GetValue(obj, null);
				if (v == null) return null;
				if (v is bool b) return b;
				if (bool.TryParse(v.ToString(), out var b2)) return b2;
				return null;
			}
			catch { return null; }
		}

		#endregion
	}
}
