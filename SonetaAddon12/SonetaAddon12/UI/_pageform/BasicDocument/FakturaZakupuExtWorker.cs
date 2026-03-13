using agemit.Lech.Workflow;
using agemit.Lech.Workflow.UI;
using agemit.Lech.Workflow.Verifiers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Org.BouncyCastle.Ocsp;
using Soneta.Business;
using Soneta.Business.App;
using Soneta.Business.Db;
using Soneta.Business.UI;
using Soneta.Core;
using Soneta.Core.DbTuples;
using Soneta.CRM;
using Soneta.EwidencjaVat;
using Soneta.Handel;
using Soneta.Handel.Forms;
using Soneta.Handel.RelacjeDokumentow.Api;
using Soneta.Kadry;
using Soneta.Kasa;
using Soneta.Ksiega;
using Soneta.PracaZdalna;
using Soneta.PulpitHandlowca;
using Soneta.Tools;
using Soneta.Towary;
using Soneta.Types;
using Soneta.Workflow.Dms;
using Soneta.Workflow.Dms.Config;
using Soneta.Zadania;
using Soneta.Zadania.Budzetowanie;
using Svg;
using System;
using Soneta.Workflow.UI;
using Soneta.Workflow;
using Soneta.Workflow.Forms;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using static agemit.Lech.Workflow.FakturaZakupuExtWorker;
using static Soneta.Core.KSeF.API.Models;
using static Soneta.CRM.Workers.ZmienFormePrawnaKontrahentowWorker;
using static Soneta.Deklaracje.VAT.WspoczynnikVATService;
using Soneta.Workflow.UI.Params;
using System.Runtime.CompilerServices;
using System.Reflection;
using Cc.Lech;
using PolaczKSeF;
using JetBrains.Annotations;
using static Soneta.Handel.Forms.ZakresKategoriiViewInfo;
using Soneta.Samochodowka;

[assembly: Worker(typeof(FakturaZakupuExtWorker))]
namespace agemit.Lech.Workflow
{
	public partial class FakturaZakupuExtWorker
	{
		public ViewInfo elementyVat;
		public DbTupleRel focusedValueElementyVat;
		public DbTupleRel[] selectedValueElementyVat;

		public ViewInfo kierownicy;
		public DbTupleRel focusedValueKierownicy;
		public DbTupleRel[] selectedValueKierownicy;

		public ViewInfo budzet;

		public ViewInfo elementyPZ;
		public DbTupleRel focusedValuePZ;
		public DbTupleRel[] selectedValuePZ;

		[Context]
		public Session Session { get; set; }
		[Context]
		public Login Login { get; set; }
		[Context]
		public Context Context { get; set; }
		BasicDocument basic;
		[Context]
		public BasicDocument Basic
		{
			get => basic; set
			{
				basic = value; ZatwierdzenieZakupuVerifier.Add(value); ZgodnoscDokumentuZVatVerifier.Add(value);
			}
		}

		public bool IsVisible => Basic.DbTuple != null ? Basic.DbTuple.Definicja.Symbol == "FVZ" : false;
		public bool IsVisibleDzialInwestycyjny => false;
		public Task Task { get => new _RefWorkflowWorker() { Session = Session, GuidedRow = Basic }.WfTask; }

		public Operator Odpowiedzialny { get => Basic.DbTuple.Fields["Odpowiedzialny"] as Operator; set { Basic.DbTuple.Fields["Odpowiedzialny"] = value; } }
		public object GetListOdpowiedzialny() => Session.GetBusiness().Operators.ByName[new FieldCondition.Equal("Locked", false)];

		public DokumentHandlowy DokZakup { get; set; }

		RowCondition cond = new FieldCondition.Like("Definicja.Symbol", "FZ");
		RowCondition cond3 = new FieldCondition.Equal("Stan", "Zatwierdzony");

		public ZakupEwidencja[] DokZakup2 { get; set; }

		public View DokumentyPZ => Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "DokumentyPZ")].CreateView();

		public View DokumentyZakupuList => Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "DokumentyZakupuList")].CreateView();

		public View DokumentyPZ2 => Session.GetHandel().DokHandlowe.WgDefinicja.CreateView();

		public DokumentHandlowy Handlowy
		{
			get
			{
				var relacje = Basic.DbTuple?.Relations.Cast<DbTupleRel>().Where(r => r.Definicja.Name == "DokumentyPZ");
				DbTupleRel dokhan = relacje.Count() > 0 ? relacje.First() : null;
				return dokhan != null ? dokhan.Host as DokumentHandlowy : null;
			}
		}
		public DokumentHandlowy ZakupEwi { get; set; }
		public DokumentHandlowy Zakup
		{
			get
			{
				var zakup = Handlowy != null
					?
						Handlowy.DokumentyHandlowe.Count() == 1
						?
							Handlowy.DokumentyHandlowe[0]
						:
							Handlowy.Podrzędne["Handlowy"].Dokument != null
							?
								Handlowy.Podrzędne["Handlowy"].Dokument
							:
								Handlowy.Podrzędne["Korekta"].Dokument != null
								?
									Handlowy.Podrzędne["Korekta"].Dokument.Podrzędne["Korekta"].Dokument != null
									?
										Handlowy.Podrzędne["Korekta"].Dokument.Podrzędne["Korekta"].Dokument.Podrzędne["Korekta"].Dokument != null
										?
											Handlowy.Podrzędne["Korekta"].Dokument.Podrzędne["Korekta"].Dokument.Podrzędne["Korekta"].Dokument.Podrzędne["Handlowy"].Dokument
										:
											Handlowy.Podrzędne["Korekta"].Dokument.Podrzędne["Korekta"].Dokument.Podrzędne["Handlowy"].Dokument
									:
										Handlowy.Podrzędne["Korekta"].Dokument.Podrzędne["Handlowy"].Dokument
								:
								Handlowy.Nadrzędne["Handlowy"].Dokument != null
									?
									Handlowy.Nadrzędne["Handlowy"].Dokument
									:
									Handlowy.Nadrzędne["Korygowany"].Dokument != null
										?
										Handlowy.Nadrzędne["Korygowany"].Dokument
										:
										null
					:
						TypDokumentuKosztowego == "Kosztowa" && (bool)Basic.DbTuple.Fields["Korekta"] && Basic.DbTuple.Fields["DokumentHandlowy"] != null
						?
							Basic.DbTuple.Fields["DokumentHandlowy"] as DokumentHandlowy
						:
							null;

				return zakup != null ? zakup : null;
			}
		}
		public DokEwidencji Ewidencja
		{
			get => Zakup != null
				?
					Zakup.Ewidencja != null
					?
						Zakup.Ewidencja
					:
					Basic.DbTuple.Fields["Ewidencja"] as DokEwidencji
				:
					Basic.DbTuple.Fields["Ewidencja"] as DokEwidencji;
		}

		public string Opis
		{
			get
			{
				if (Ewidencja == null)
					return (string)Basic.DbTuple.Fields["Opis"];
				else
					return Ewidencja.Opis;
			}
			set
			{
				if (Ewidencja == null)
					Basic.DbTuple.Fields["Opis"] = value;
				else
					Ewidencja.Opis = value;
			}
		}
		public DokumentHandlowy WygenerowanePK
		{
			get; set;
		}
		public string TypDokumentuKosztowego { get => Basic.DbTuple.Fields["TypDokumentuKosztowego"].ToString(); set => Basic.DbTuple.Fields["TypDokumentuKosztowego"] = value; }
		public object GetListTypDokumentuKosztowego() => new WorkflowSettings() { Session = Session }?.TypyDokumentKosztowychDlaFakturyWorkflow.Split(',');
		public string KontrahentNIP => Basic.BusinessEntity?.NIP;

		#region Rachunek bankowy
		public RachunekBankowyPodmiotu RachunekPodmiotu
		{
			get => Basic.DbTuple.Fields["RachunekPodmiotu"] as RachunekBankowyPodmiotu;
			set { Basic.DbTuple.Fields["RachunekPodmiotu"] = value; Session.InvokeChanged(); }
		}
		public object GetListRachunekPodmiotu() =>
			Basic.BusinessEntity != null
			?
				(Basic.BusinessEntity as Kontrahent).Rachunki.ToArray()
			:
				null;
		public bool IsVisibleRachunekPodmiotu => Basic.BusinessEntity != null && Basic.BusinessEntity is Kontrahent;
		#endregion

		public ViewInfo ElementyVat
		{
			get
			{
				if (elementyVat == null)
				{
					elementyVat = new ViewInfo();
					elementyVat.InitContext += ElementyVat_InitContext;
					elementyVat.CreateView += ElementyVat_CreateView;

				}
				return elementyVat;
			}
		}

		private void ElementyVat_InitContext(object sender, ContextEventArgs args)
		{
			args.Context.TryAdd(() => (DbTupleFieldDefinition)((Soneta.Business.Runtime.IRuntimeRowDefinition)Basic.DbTuple.Definicja).FieldByName("ElementyVat"));
		}
		private void ElementyVat_CreateView(object sender, CreateViewEventArgs args)
		{

			args.View = Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "ElementyVat")].CreateView();
		}
		public DbTupleRel FocusedValue
		{
			get => focusedValueElementyVat;
			set => focusedValueElementyVat = value == null ? Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "ElementyVat")].GetNext() as DbTupleRel : value;
		}
		public DbTupleRel[] SelectedValue { get; set; }
		public ViewInfo Kierownicy
		{
			get
			{
				if (kierownicy == null)
				{
					kierownicy = new ViewInfo();
					kierownicy.InitContext += Kierownicy_InitContext;
					kierownicy.CreateView += Kierownicy_CreateView;

				}
				return kierownicy;
			}
		}
		private void Kierownicy_InitContext(object sender, ContextEventArgs args)
		{
			args.Context.TryAdd(() => (DbTupleFieldDefinition)((Soneta.Business.Runtime.IRuntimeRowDefinition)Basic.DbTuple.Definicja).FieldByName("Operatorzy"));
		}
		private void Kierownicy_CreateView(object sender, CreateViewEventArgs args)
		{

			args.View = Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "Operatorzy")].CreateView();
		}
		public DbTupleRel KierownicyFocusedValue
		{
			get => focusedValueKierownicy;
			set => focusedValueKierownicy = value == null ? Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "Operatorzy")].GetNext() as DbTupleRel : value;
		}
		public DbTupleRel[] SelectedValue2 { get; set; }

		#region Budzet
		public ViewInfo Budzet
		{
			get
			{
				if (budzet == null)
				{
					budzet = new ViewInfo();
					budzet.InitContext += Budzet_InitContext;
					budzet.CreateView += Budzet_CreateView;

				}
				return budzet;
			}
		}

		private void Budzet_InitContext(object sender, ContextEventArgs args) { }

		private void Budzet_CreateView(object sender, CreateViewEventArgs args)
		{
			args.View = Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "Budzet")].CreateView();
		}

		public object DodajBudzet()
		{

			return QueryContextInformation.Create<DodajBudzetParams>(DodajBudzetInternal);
		}

		public object DodajBudzetInternal(DodajBudzetParams prms)
		{
			using (var trans = Session.Logout(true))
			{
				var FieldDef = (DbTupleFieldDefinition)((Soneta.Business.Runtime.IRuntimeRowDefinition)Basic.DbTuple.Definicja).FieldByName("Budzet");
				var Rel = new DbTupleRel(Basic.DbTuple, FieldDef);
				Session.GetCore().TuplesRelations.AddRow(Rel);

				if (prms.PozycjaBudzProj2 != null)
				{
					Rel.Features["PozycjaBudzetu"] = prms.PozycjaBudzProj2;
				}
				else
				{
					MessageBoxProvider.GetMessageBoxService(Session).Show("Nie wybrano pozycji budżetowej");
				}
				Rel.Features["KwotaBudzetu"] = prms.Kwota;
				Rel.Host = prms.Projekt;
				Rel.Features["ProjektBudzetu"] = prms.Projekt;
				trans.CommitUI();
			}
			return null;
		}

		public class DodajBudzetParams : ContextBase
		{
			public DodajBudzetParams(Context context) : base(context) { }

			[Priority(1)]
			[Caption("Budżet")]

			public Projekt Projekt { get; set; }

			public Currency Kwota { get; set; }
			public PozycjaBudzProj PozycjaBudzProj2 { get; set; }
			public object GetListPozycjaBudzProj2()
			{
				View view = Session.GetZadania().PozycjeBudzProj.CreateView();
				view.Condition &= new FieldCondition.Equal("BudzetProjektu.Nazwa", Projekt.Nazwa);
				LookupInfo.Item item = new LookupInfo.ViewItem(view, new PathPropertyInfo[]
				{
					new PathPropertyInfo(typeof(PozycjaBudzProj), "Nazwa")
				});
				item.ViewInfoType = Type.GetType(("PozycjaBudzProj,Soneta.Zadania.Budzetowanie.PozycjaBudzProj"));
				return item;
			}
			#endregion
		}

		#region DodajKierownika
		public object DodajKierownika()
		{
			return QueryContextInformation.Create<DodajKierownikaParams>(DodajKierownikaInternal);
		}

		public object DodajKierownikaInternal(DodajKierownikaParams prac)
		{
			using (var trans = Session.Logout(true))
			{
				string operatorzyList = "";

				var FieldDef = (DbTupleFieldDefinition)((Soneta.Business.Runtime.IRuntimeRowDefinition)Basic.DbTuple.Definicja).FieldByName("Operatorzy");
				var Rel = new DbTupleRel(Basic.DbTuple, FieldDef);
				Session.GetCore().TuplesRelations.AddRow(Rel);

				operatorzyList += prac.Operators2.ID.ToString() + " ";
				Basic.Features["Kiery"] += operatorzyList;
				Rel.Host = prac.Operators2;

				trans.CommitUI();
			}
			return null;
		}

		public class DodajKierownikaParams : ContextBase
		{
			public DodajKierownikaParams(Context context) : base(context) { }

			[Priority(40)]
			[Caption("Kierownicy")]
			public Operator Operators2 { get; set; }

			public object GetListOperators2()
			{
				return Session.GetBusiness().Operators.ByName.ToList().Where(p => p.Locked != true).Where(p => !p.Nazwa.ToLower().Contains("agemit"));
			}
		}
		#endregion

		public ViewInfo ElementyPZ
		{
			get
			{
				if (elementyPZ == null)
				{
					elementyPZ = new ViewInfo();
					elementyPZ.InitContext += ElementyPZ_InitContext;
					elementyPZ.CreateView += ElementyPZ_CreateView;

				}
				return elementyPZ;
			}
		}
		public class WParams : ContextBase
		{
			public WParams(Context context) : base(context) { }
		}
		protected View ViewCreate(DokHandloweViewInfo.WParams pars)
		{

			View view = HandelModule.GetInstance(pars.Session).DokHandlowe.WgDefinicja.CreateView();
			return view;
		}
		private void ElementyPZ_InitContext(object sender, ContextEventArgs args)
		{
			if (!args.Context.Contains(typeof(WParams)))
				args.Context.Set(new WParams(args.Context));

		}
		private void ElementyPZ_CreateView(object sender, CreateViewEventArgs args)
		{
			DokHandloweViewInfo.WParams parameters;
			if (!args.Context.Get(out parameters))
				return;
			var cond = RowCondition.Empty;
			if (parameters.Kontrahent != null)
				cond &= new FieldCondition.Equal("Kontrahent", Basic.BusinessEntity as Kontrahent);
			if (parameters.Definicja != null)
				cond &= new FieldCondition.Equal("Definicja", "PZ 2");

			args.View.Condition = cond;
			parameters.Kontrahent = Basic.BusinessEntity as Kontrahent;
			args.View = ViewCreate(parameters);
		}

		public string Metryka => Task != null ? Tools.GetHistory(Task.WFHistory, false) : "";
		public bool IsVisiblePolaKaucyjna
		{
			get
			{
				if ((bool)Basic.DbTuple.Fields["Kaucyjna"] == true)
					return true;
				return false;

			}
		}
		public bool IsVisibleKaucyjna
		{
			get
			{
				return TypDokumentuKosztowego == "Faktura kosztowa budowlana" || TypDokumentuKosztowego == "Faktura usługowa budowlana" || TypDokumentuKosztowego == "Okna";
			}
		}
	}

	public partial class FakturaZakupuExtWorker
	{
		#region DodajPZ (UtworzHandlowy)

		public object DodajPZ() { return QueryContextInformation.Create<WidokPZViewInfo.WParams>(DodajPZInternal); }
		private object DodajPZInternal(WidokPZViewInfo.WParams prms)
		{
			DokumentHandlowy dokumentHandlowy = null;
			using (var trans = Session.Logout(true))
			{
				if (prms != null)
				{
					dokumentHandlowy = prms.Dokument2;
					dokumentHandlowy.Features["Basic"] = Basic;
					var FieldDef = (DbTupleFieldDefinition)((Soneta.Business.Runtime.IRuntimeRowDefinition)Basic.DbTuple.Definicja).FieldByName("DokumentyPZ");
					var Rel = new DbTupleRel(Basic.DbTuple, FieldDef);
					Session.GetCore().TuplesRelations.AddRow(Rel);
					Rel.Host = dokumentHandlowy;
				}
				trans.CommitUI();
			}
			Session.InvokeChanged();
			return dokumentHandlowy;
		}

		Pracownik pracownik;
		public Pracownik Pracownik { get; set; }
		public object GetListPracownik()
		{
			View view = Session.GetKadry().Pracownicy.WgKodu.CreateView();
			LookupInfo.Item item = new LookupInfo.ViewItem(view, new PathPropertyInfo[]
			{
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Pracownik.Kod")
			});

			item.ViewInfoType = Type.GetType(("Pracownik,Soneta.Kadry.Pracownik"));

			return view;
		}
		public class DodajPZParams : ContextBase
		{
			DokumentHandlowy dokument;
			[Caption("Dokument"), Priority(11)]
			public DokumentHandlowy Dokument
			{
				get => dokument;

				set
				{
					if (new _RefTuplesWorker() { Guided = value }.RefTuplesCount > 0)
					{
						throw new Exception("Wybrana PZ posiada już podpięty dokument");
					}
					else
						dokument = value; OnChanged();
				}
			}
			private BasicDocument Basic { get; set; }

			public DodajPZParams(Context context, BasicDocument basicDocument) : base(context)
			{

				Basic = basicDocument;
				OkresFT = FromTo.Month(basicDocument.Date);
			}

			private Kontrahent kont;

			[Hidden]
			public Kontrahent Kontrahent2
			{
				get
				{
					if (kont == null && Basic.BusinessEntity != null)
					{
						kont = Basic.BusinessEntity as Kontrahent;
					}
					return kont;
				}
				set
				{
					kont = value;
					OnChanged();
				}
			}

			private string _def;
			[Hidden]
			[Priority(12)]
			[Caption("Definicja")]
			public string Definicja
			{
				get
				{
					if (_def == null)
					{
						string def = Session.GetHandel().DefDokHandlowych.WgSymbolu[Basic.DbTuple.Fields["TypDokumentuKosztowego"].ToString() == "Zakup RR" ? "PZ RR 2" : "PZ 2"].Symbol.ToString();

						_def = def;
					}
					return _def;
				}
				set
				{
					_def = value;
					OnChanged();
				}
			}

			FromTo okresFT;
			[Priority(10)]
			[Caption("Okres")]
			public FromTo OkresFT
			{
				get
				{
					return this.okresFT;
				}
				set
				{
					if (this.okresFT == value)
					{
						return;
					}
					this.okresFT = value;
					this.OnChanged(EventArgs.Empty);
				}
			}

			public object GetListDokument()
			{
				View view = Session.GetHandel().DokHandlowe.NumerWgNumeruDokumentu.CreateView();
				LookupInfo.Item item = new LookupInfo.ViewItem(view, new PathPropertyInfo[]
				{
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Symbol"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Obcy.Numer"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Pelny")
				});
				item.ViewInfoType = Type.GetType("WidokPZViewInfo,Soneta.Handel");
				return item;
			}
		}
		#endregion

		public DokumentHandlowy DokH
		{
			get

			{
				return Basic.DbTuple.Fields["DokumentZakupuF"] as DokumentHandlowy;
			}
			set
			{
				Basic.DbTuple.Fields["DokumentZakupuF"] = value;

			}
		}
		public object GetListDokH()
		{
			View view = Session.GetHandel().DokHandlowe.CreateView();

			LookupInfo.Item item = new LookupInfo.ViewItem(view, new PathPropertyInfo[]
					{
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Symbol"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Obcy.Numer"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Pelny")
					});

			item.ViewInfoType = Type.GetType(("agemit.Lech.Workflow.UI.WidokFZ2ViewInfo,agemit.Lech.Workflow"));

			return item;
		}

		public object DodajZakup() { return QueryContextInformation.Create<WidokFZViewInfo.WParams>(DodajZakupInternal); }
		private object DodajZakupInternal(WidokFZViewInfo.WParams prms)
		{
			DokumentHandlowy dokumentHandlowy = null;
			using (var trans = Session.Logout(true))
			{
				if (prms != null)
				{

					Basic.DbTuple.Fields["DokumentZakupuF"] = prms.Dokument2;

				}
				trans.CommitUI();
			}
			Session.InvokeChanged();
			return dokumentHandlowy;
		}

		public void DodajDoZakupu()
		{
			using (var trans = Session.Logout(true))
			{
				WidokFZViewInfo.WParams kk = new WidokFZViewInfo.WParams(Context, Basic);
				if (Basic.DbTuple.Relations.Where(r => r.Definicja.Name == "Budzet").Any())
				{
					foreach (DbTupleRel elemmpk in Basic.DbTuple.Relations.Where(r => r.Definicja.Name == "Budzet"))
					{
						UtworzOpisAnalitycznyZakup(

							(
							Basic.DbTuple.Fields["DokumentZakupuF"] as DokumentHandlowy).Ewidencja as ZakupEwidencja,

							   elemmpk.Host.ToString(),
							   elemmpk.Features.GetCurrency("KwotaBudzetu"),
							   elemmpk.Host as BudzetProjektu,
							   elemmpk.Features["PozycjaBudzetu"] as PozycjaBudzProj
							   );
					}
				}
				else
				{
					throw new Exception("Brak pozycji budżetu");
				}

				trans.CommitUI();
			}
		}

		public bool IsVisibleDodajDoZakupu => Basic.DbTuple.Fields["DokumentZakupuF"] != null;

		#region UtworzZakup
		public object UtworzZakup()
		{
			if (Handlowy == null)
				return null;

			DokumentHandlowy handlowylubkorekta = Handlowy.Podrzędne["Korekta"].Główny != null ? Handlowy.Podrzędne["Korekta"].Główny : Handlowy;
			DokumentHandlowy podrzedny = null;
			using (var trans = Session.Logout(true))
			{

				var defRelacji = handlowylubkorekta.Definicja.Podrzedne.First(defRel => defRel.PodrzedneDefinicje.Any(d => d.Features.GetBool("DomyślnyZakup")));

				var lista = Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "DokumentyPZ")];

				List<DokumentHandlowy> dokumenty = new List<DokumentHandlowy>();

				List<DokumentHandlowy> zakupy = new List<DokumentHandlowy>();
				var cond = RowCondition.Empty;
				cond &= new FieldCondition.Equal("Definicja", "KFZ");
				cond &= new FieldCondition.Equal("Definicja", "PZ 2");
				var listaDokZak = Session.GetHandel().DokHandlowe.WgDefinicja.CreateView();
				listaDokZak.Condition = cond;

				foreach (var rel in Basic.DbTuple.Relations[new FieldCondition.Equal("Definicja.Name", "DokumentyPZ")])
				{
					var h = rel.Host as DokumentHandlowy;
					DokumentHandlowy klh = h.Podrzędne["Korekta"].Główny != null ? h.Podrzędne["Korekta"].Główny : h;
					dokumenty.Add(klh);
				}
				var defdokpod = defRelacji.PodrzedneDefinicje.First(d => d.Podrzedna.Features.GetBool("DomyślnyZakup")).Podrzedna;
				DolaczPodrzedne(dokumenty.ToArray(), defdokpod.Symbol);
				podrzedny = handlowylubkorekta.Podrzędne["Handlowy"].Główny;
				podrzedny.Obcy.Numer = Basic.DbTuple.Fields["NumerDokumentu"].ToString();
				podrzedny.Data = Basic.DateOfDocument;
				podrzedny.Obcy.DataOtrzymania = (Date)Basic.Date;
				podrzedny.Kontrahent = Basic.BusinessEntity as Kontrahent;
				try
				{
					foreach (dynamic platnosc in podrzedny.Platnosci)
					{
						platnosc.TerminDni = (int)Basic.DbTuple.Fields["TerminKontrahenta"];
						if (RachunekPodmiotu != null)
							if (!platnosc.IsReadOnlyRachunek())
								platnosc.Rachunek = RachunekPodmiotu;
					}
				}
				catch { }
				Tools.CopyAssistant(podrzedny, Basic, Metryka);
				Basic.DbTuple.Fields["DokumentHandlowy"] = podrzedny;
				trans.CommitUI();
			}
			return podrzedny;
		}
		public bool IsVisibleUtworzZakup => Zakup == null;
		void DolaczPodrzedne(DokumentHandlowy[] invoices, string nazwa)
		{

			var relationsApi = Session.GetRequiredService<IRelacjeService>();

			relationsApi.NowyPodrzednyZbiorczy(
				invoices,
				nazwa);
		}

		#endregion

		#region ZatwierdzZakup
		public object ZatwierdzZakup()
		{
			using (var trans = Session.Logout(true))
			{
				Zakup.Stan = StanDokumentuHandlowego.Zatwierdzony;
				trans.CommitUI();
			}
			using (var trans = Session.Logout(true))
			{
				Zakup.Ewidencja.NumerDodatkowy = Basic.Number.NumerPelny;
				Zakup.Ewidencja.Features["Basic"] = Basic;
				Zakup.Ewidencja.DataWplywu = Basic.Date;
				if (Basic.DbTuple.Definicja.Features["DefEwidencja"] != null)
					Zakup.Ewidencja.Definicja = Basic.DbTuple.Definicja.Features["DefEwidencjaHan"] as DefinicjaDokumentu;
				Tools.CopyAssistant(Zakup.Ewidencja, Basic, Metryka);
				trans.CommitUI();
			}
			Context ctx = Context.Empty.Clone(Zakup.Session);
			ctx.Set((Soneta.Core.IKomunikatKSeFHost)Zakup);
			ctx.Set(Zakup);
			PolaczKSeFWorker polacz = new PolaczKSeFWorker();
			return polacz.PolaczPlikKSeF(Zakup, ctx, Zakup.Session);
		}
		public bool IsVisibleZatwierdzZakup => Zakup != null && Ewidencja == null;
		#endregion

		#region PodepnijZakup
		public object PodepnijZakup() { return QueryContextInformation.Create<PodepnijZakupParams>(PodepnijZakupInternal); }
		public bool IsVisiblePodepnijZakup => TypDokumentuKosztowego == "Kosztowa" && (bool)Basic.DbTuple.Fields["Korekta"] && Basic.DbTuple.Fields["DokumentHandlowy"] == null;
		public object PodepnijZakupInternal(PodepnijZakupParams prms)
		{
			var dokHandlowy = prms.DokumentHandlowy;

			using (var trans = Session.Logout(true))
			{
				Basic.DbTuple.Fields["DokumentHandlowy"] = dokHandlowy;

				if (dokHandlowy.Ewidencja != null)
				{
					dokHandlowy.Ewidencja.NumerDodatkowy = Basic.Number.NumerPelny;

					Tools.CopyAssistant(dokHandlowy.Ewidencja, Basic, Metryka);

					Basic.DbTuple.Fields["Ewidencja"] = dokHandlowy.Ewidencja;
				}

				trans.CommitUI();
			}
			return null;
		}
		public class PodepnijZakupParams : ContextBase
		{
			public PodepnijZakupParams(Context context, BasicDocument basic) : base(context)
			{
				Basic = basic;
			}

			private BasicDocument Basic { get; set; }

			public DokumentHandlowy DokumentHandlowy { get; set; }
			public object GetListDokumentHandlowy()
			{
				DokHandloweViewInfo.WParams info = new DokHandloweViewInfo.WParams(Context);
				if ((info.Kontrahent == null && Basic.BusinessEntity != null) || info.Kontrahent != (Basic.BusinessEntity as Kontrahent))
					info.Kontrahent = Basic.BusinessEntity as Kontrahent;
				return null;
			}
		}
		#endregion

		public object GenerujPKWrk()
		{
			return Generuj(Session, Basic);
		}

		#region UtworzFS
		public void UtworzFS()
		{
			using (var trans = Session.Logout(true))
			{
				DokumentHandlowy FS = new DokumentHandlowy();

				DefDokHandlowego definicjaDokumentu = Session.GetHandel().DefDokHandlowych.WgSymbolu["FS"];
				Session.AddRow(FS);
				FS.Definicja = definicjaDokumentu;
				FS.Dostawa.Termin = (Date)Basic.DbTuple.Fields["DataDostawy"];
				FS.Kontrahent = Basic.BusinessEntity as Kontrahent;
				Basic.DbTuple.Fields["DokFS"] = FS;
				FS.Features["TerminKaucji"] = Basic.DbTuple.Fields["TerminKaucji"];
				FS.Features["TerminKaucji2"] = Basic.DbTuple.Fields["TerminKaucji2"];
				Currency wys1 = (Currency)Basic.DbTuple.Fields["WysokoscKaucji"];
				Currency wys2 = (Currency)Basic.DbTuple.Fields["WysokoscKaucji2"];
				FS.Features["WysokoscKaucji"] = wys1.Value;
				FS.Features["WysokoscKaucji2"] = wys2.Value;
				string terminK1 = "";
				if ((Date)Basic.DbTuple.Fields["TerminKaucji"] != Date.Empty)
				{
					terminK1 = $"Kaucja w wysokości: {Basic.DbTuple.Fields["WysokoscKaucji"]} zatrzymana do {Basic.DbTuple.Fields["TerminKaucji"]}";
				}
				string terminK2 = "";
				if ((Date)Basic.DbTuple.Fields["TerminKaucji2"] != Date.Empty)
				{
					terminK2 = $"Kaucja w wysokości: {Basic.DbTuple.Fields["WysokoscKaucji2"]} zatrzymana do {Basic.DbTuple.Fields["TerminKaucji2"]}" + Environment.NewLine;
				}
				string numer = $"Wartość faktury rozliczona z dokumentem nr: {Basic.DbTuple.Fields["NumerDokumentu"]}";
				FS.Opis += terminK1 + Environment.NewLine + terminK2 + numer;

				Tools.CopyAssistant(FS, Basic, Metryka);
				trans.CommitUI();
			}
			Session.InvokeChanged();

		}
		#endregion
		#region ZatwierdzFS
		public void ZatwierdzFS()
		{
			DokumentHandlowy dokFSBufor = null;
			if ((Basic.DbTuple.Fields["DokFS"] as DokumentHandlowy).Stan == StanDokumentuHandlowego.Bufor)
			{
				using (var trans = Session.Logout(true))
				{

					dokFSBufor = Basic.DbTuple.Fields["DokFS"] as DokumentHandlowy;
					dokFSBufor.Stan = StanDokumentuHandlowego.Zatwierdzony;

					trans.CommitUI();
				}
			}
			Session.InvokeChanged();
		}
		public bool IsVisibleZatwierdzFS => Basic.DbTuple.Fields["DokFS"] != null;
		#endregion

		#region UtworzEwidencje
		public object UtworzEwidencje()
		{
			ZakupEwidencja ewidencja = new ZakupEwidencja();
			using (var trans = Session.Logout(true))
			{
				Session.AddRow(ewidencja);
				if (Basic.DbTuple.Definicja.Features["DefEwidencja"] != null)
					ewidencja.Definicja = Basic.DbTuple.Definicja.Features["DefEwidencja"] as DefinicjaDokumentu;
				ewidencja.DataWplywu = Basic.Date;
				ewidencja.Podmiot = Basic.BusinessEntity;
				ewidencja.DataDokumentu = Basic.DateOfDocument;

				ewidencja.Opis = Basic.DbTuple.Fields["Opis"].ToString();
				ewidencja.NumerDokumentu = (string)Basic.DbTuple.Fields["NumerDokumentu"];
				ewidencja.NumerDodatkowy = Basic.Number.NumerPelny;
				ewidencja.Features["Basic"] = Basic;
				Basic.DbTuple.Fields["Ewidencja"] = ewidencja;

				ewidencja.Features["TerminKaucji"] = Basic.DbTuple.Fields["TerminKaucji"];
				ewidencja.Features["TerminKaucji2"] = Basic.DbTuple.Fields["TerminKaucji2"];
				ewidencja.Features["WysokoscKaucji"] = Basic.DbTuple.Fields["WysokoscKaucji"];
				ewidencja.Features["WysokoscKaucji2"] = Basic.DbTuple.Fields["WysokoscKaucji2"];

				#region Tworzenie VAT

				if ((bool)Basic.DbTuple.Fields["NieDoOdliczenia"])
				{
					ewidencja.PodlegaVAT = false;
					ewidencja.Wartosc = (Currency)Basic.DbTuple.Fields["Wartosc"];
				}
				else
					foreach (DbTupleRel elemVat in Basic.DbTuple.Relations.Where(r => r.Definicja.Name == "ElementyVat"))
					{
						UtworzVAT(
							Basic.DbTuple,
							ewidencja,
							(elemVat.Host as DefinicjaStawkiVat).Stawka.ToString(),
							elemVat.Features.GetCurrency("Netto"),
							elemVat.Features.GetCurrency("Brutto"),
							elemVat.Features.GetCurrency("Vat"),
							Enum.GetValues(typeof(OdliczeniaVAT)).Cast<OdliczeniaVAT>().FirstOrDefault(o => o.ToString() == elemVat.Features.GetString("Odliczenia")),
							Enum.GetValues(typeof(RodzajZakupuVAT)).Cast<RodzajZakupuVAT>().FirstOrDefault(r => r.ToString() == elemVat.Features.GetString("Rodzaj")),
							Enum.GetValues(typeof(GrupaElementuVAT)).Cast<GrupaElementuVAT>().FirstOrDefault(r => r.ToString() == elemVat.Features.GetString("Grupa")),
							elemVat.Features.GetPercent("NKUP"),
							elemVat.Features["NrPojazdu"] as Pojazd

							);
					}
				#endregion

				#region Tworzenie opisu analitycznego
				foreach (DbTupleRel elemmpk in Basic.DbTuple.Relations.Where(r => r.Definicja.Name == "Budzet"))
				{
					var ksiegowyNumerProjektu =
	(elemmpk?.Features["PozycjaBudzetu"] as PozycjaBudzProj)?
		.BudzetProjektu?.Features["Projekt"] is Projekt projekt2 &&
	!string.IsNullOrWhiteSpace(projekt2.Features?.GetString("KsiegowyNumerProjektu"))
		? projekt2.Features.GetString("KsiegowyNumerProjektu")
		: "";

					UtworzOpisAnalityczny(
						Basic.DbTuple,
						ewidencja,
						elemmpk.Host.ToString(),
						elemmpk.Features.GetCurrency("KwotaBudzetu"),
						elemmpk.Host as BudzetProjektu,
						elemmpk.Features["PozycjaBudzetu"] as PozycjaBudzProj,
						ksiegowyNumerProjektu
						);
					var pozycja = elemmpk.Features["PozycjaBudzetu"] as PozycjaBudzProj;
					var budzet2 = pozycja?.BudzetProjektu;
					var projekt = budzet2?.Features["Projekt"] as Projekt;
					var numerProjektu = projekt?.Features.GetString("KsiegowyNumerProjektu");

					if (!string.IsNullOrWhiteSpace(numerProjektu))
					{
						ewidencja.Features["NrZlecenia"] = numerProjektu + " ";
					}
				}
				#endregion

				#region Uzupełnianie płatności
				foreach (dynamic platnosc in ewidencja.Platnosci)
				{
					platnosc.TerminDni = (int)Basic.DbTuple.Fields["TerminKontrahenta"];
					if (((Currency)Basic.DbTuple.Fields["Wartosc"]).Symbol != "PLN")
						platnosc.TabelaKursowa = Session.GetKasa().Waluty.TabeleKursowe.WgNazwy["NBP - kurs średni"];
					if (RachunekPodmiotu != null)
						if (!platnosc.IsReadOnlyRachunek())
							platnosc.Rachunek = RachunekPodmiotu;
				}

				#endregion
				 Tools.CopyAssistant(ewidencja, Basic, Metryka);
				trans.CommitUI();
			}
			Context ctx = Context.Empty.Clone(ewidencja.Session);
			ctx.Set((Soneta.Core.IKomunikatKSeFHost)ewidencja);
			ctx.Set(ewidencja);
			PolaczKSeFWorker polacz = new PolaczKSeFWorker();
			return polacz.PolaczPlikKSeF(ewidencja, ctx, ewidencja.Session);
		}

		public bool IsVisibleUtworzEwidencje => Ewidencja == null && ((TypDokumentuKosztowego == "Kosztowa") || (TypDokumentuKosztowego == "Faktura kosztowa budowlana")
			|| (TypDokumentuKosztowego == "Faktura usługowa budowlana")
		|| (TypDokumentuKosztowego == "Faktura magazynowa budowlana")
			|| (TypDokumentuKosztowego == "Faktura magazynowa budowlana")
			|| (TypDokumentuKosztowego == "Faktura magazynowa baza")
			|| (TypDokumentuKosztowego == "Okna"));
		public void UtworzVAT(DbTuple tuple, ZakupEwidencja dokEwid, string stawka, Currency kwotaNetto, Currency kwotaBrutto, Currency kwotaVAT, OdliczeniaVAT odliczenie, RodzajZakupuVAT rodzajZakupuVAT, GrupaElementuVAT grupa, Percent nkup, Pojazd pojazd)
		{
			EwidencjaVatModule ewm = EwidencjaVatModule.GetInstance(dokEwid);
			VATEwidencja vatEwidencja = dokEwid;
			CoreModule cm = CoreModule.GetInstance(dokEwid);

			string Stawka = stawka;
			string netto = kwotaNetto.ToString();
			string waluta = kwotaNetto.Symbol;

			ElemEwidencjiVAT elem;

			var typEwidencjiVat = NagEwidencjiVATAkcyzy.GetTypEwidecjiVAT(vatEwidencja.Typ);
			vatEwidencja.PodlegaVAT = true;

			switch (typEwidencjiVat)
			{
				case TypEwidencjiVAT.Sprzedaż: elem = new ElemEwidencjiVATSprzedaz(vatEwidencja); break;
				case TypEwidencjiVAT.Zakup: elem = new ElemEwidencjiVATZakup(vatEwidencja); break;
				default:
					throw new ArgumentOutOfRangeException(
						"context",
						string.Format("Nie można zaimportować pozycji VAT dla typu ewidencji VAT: {0}", typEwidencjiVat));
			}

			EwidencjaVatModule.GetInstance(vatEwidencja).EleEwidencjiVATT.AddRow(elem);

			var definicjaStawki = cm.DefStawekVat.WgKodu[Stawka];
			elem.DefinicjaStawki = definicjaStawki ?? throw new Exception(
					string.Format(
						"Nie znaleziono definicji stawki VAT w wysokości .{0}.", Stawka));
			elem.Netto = kwotaNetto;
			elem.VAT = kwotaVAT;
			elem.Brutto = kwotaBrutto;
			elem.Grupa = grupa;
			elem.Rodzaj = rodzajZakupuVAT;
			elem.Koszty.NKUPProcent = nkup;
			elem.Features["NrPojazdu"] = pojazd;
		}
		public void UtworzOpisAnalityczny(DbTuple tuple, ZakupEwidencja dokEwid, string elemSlownika, Currency kwota, BudzetProjektu projekt, PozycjaBudzProj pozycjaBudzetu, string numerZlecenia)
		{
			ElementOpisuEwidencji elementOpisu = new ElementOpisuEwidencji(dokEwid);
			Session.AddRow(elementOpisu);
			elementOpisu.Wymiar = "WN";
			elementOpisu.Symbol = elemSlownika;

			elementOpisu.PozycjaBudzProj = pozycjaBudzetu;

			elementOpisu.Opis = "";

			elementOpisu.Kwota = kwota;
			var projekt3 = (elementOpisu?.IBudzetProjektu as BudzetProjektu)?
				  .Features["Projekt"] as Projekt;

			if (projekt3?.Features != null && !string.IsNullOrWhiteSpace(numerZlecenia))
			{
				projekt3.Features["KsiegowyNumerProjektu"] = numerZlecenia;
			}

		}
		public void UtworzOpisAnalitycznyZakup(ZakupEwidencja dokEwid, string elemSlownika, Currency kwota, BudzetProjektu projekt, PozycjaBudzProj pozycjaBudzetu)
		{
			ElementOpisuEwidencji elementOpisu = new ElementOpisuEwidencji(dokEwid);
			Session.AddRow(elementOpisu);
			elementOpisu.Wymiar = "WN";
			elementOpisu.Symbol = elemSlownika;

			elementOpisu.PozycjaBudzProj = pozycjaBudzetu;

			elementOpisu.Opis = "";

			elementOpisu.Kwota = kwota;
		}
		#endregion

		#region Status w bazie VAT MF
		public object DaneZMF()
		{
			if (Basic.BusinessEntity != null || !(Basic.BusinessEntity is Kontrahent))
			{
				DaneZMfWorker wrk = new DaneZMfWorker();
				wrk.Kontrahent = Basic.BusinessEntity as Kontrahent;
				wrk.Context = Context;
				return wrk.DaneZMf();
			}
			return "Nie wybrano kontrahenta";
		}
		public bool IsVisibleDaneZMF => Basic?.BusinessEntity != null;
		#endregion

		public SposobZaplaty SposobZaplaty { get => Basic.DbTuple.Fields["SposobZaplaty"] as SposobZaplaty; set => Basic.DbTuple.Fields["SposobZaplaty"] = value; }
		public BasicDocument FakturyDMS { get => Basic.DbTuple.Fields["FakturaZakupuDMS"] as BasicDocument; set => Basic.DbTuple.Fields["FakturaZakupuDMS"] = value; }
		public BasicDocument FakturaZaliczkowaDMS { get => Basic.DbTuple.Fields["FakturaZaliczkowaDMS"] as BasicDocument; set => Basic.DbTuple.Fields["FakturaZaliczkowaDMS"] = value; }

		public View GetListFakturyDMS()
		{
			var basicDocDefs = Session.GetDms().BasicDocDefs.ByName[RowCondition.Empty];
			DmsModule km = DmsModule.GetInstance(Session);
			return km.BasicDocs.CreateView();
		}
		public View GetListFakturaZaliczkowaDMS()
		{
			var basicDocDefs = Session.GetDms().BasicDocDefs.ByName[RowCondition.Empty];
			DmsModule km = DmsModule.GetInstance(Session);
			return km.BasicDocs.CreateView();
		}

		public bool IsVisibleKoncowa => (bool)Basic.DbTuple.Fields["Koncowa"];
		public bool IsVisibleProcesZakonczony => (bool)Basic.DbTuple.Fields["ProcesZakonczony"];
		public bool IsVisibleDokumentDMS => (bool)Basic.DbTuple.Fields["Korekta"];
		public bool IsVisibleKsiegowosc => Task?.Name == "Księgowość";
		public bool IsVisibleVAT => (!(bool)Basic.DbTuple.Fields["NieDoOdliczenia"]);
		public bool IsVisibleNieDoOdliczenia => !IsVisibleVAT;
		public bool IsVisibleDodajPZ => false;
		public bool IsVisibleDodajMPK => false;
		public bool IsVisibleDodajBudzet => true;

		public bool IsVisiblePodglad
		{
			get
			{
				try
				{
					var plikKsef = Basic?.DbTuple?.Fields["PlikKSeF"];
					return plikKsef != null;
				}
				catch
				{
					return false;
				}
			}
		}

		public object Generuj(Session session, BasicDocument basic)
		{
			return Generuj(session, basic, basic);
		}

		private IReadOnlyCollection<Kaucja> PobierzKaucje(BasicDocument dokument)
		{
			List<Kaucja> kaucje = new List<Kaucja>();

			foreach ((string nazwaCechyWysokosci, string nazwaCechyDaty) in new[]
					 {
				 new Tuple<string, string>(
					 dokument.DbTuple.Fields["WysokoscKaucji"].ToString(),
					 dokument.DbTuple.Fields["TerminKaucji"].ToString()
				 ),
				 new Tuple<string, string>(
					 dokument.DbTuple.Fields["WysokoscKaucji2"].ToString(),
					 dokument.DbTuple.Fields["TerminKaucji2"].ToString()
				 )
			 })
			{
				Currency wysokosc = Currency.Parse(nazwaCechyWysokosci);
				Date data = Date.Parse(nazwaCechyDaty);

				if ((Date)dokument.DbTuple.Fields["TerminKaucji"] == Date.Empty)
					throw new Exception("Wprowadź kaucje");

				if (wysokosc != default && data != default)
				{
					kaucje.Add(new Kaucja(wysokosc, data));
				}
			}

			return kaucje;
		}

		private void DodajPlatnosciNaPk(Session session, PKEwidencja pk, IEnumerable<Kaucja> kaucje, string nrZlecenia = null)
		{
			foreach (Kaucja kaucja in kaucje)
			{
				Platnosci platnosci = session.GetKasa().Platnosci;
				Naleznosc naleznosc = new Naleznosc(pk);
				Zobowiazanie zobowiazanie = new Zobowiazanie(pk);

				platnosci.AddRow(naleznosc);
				platnosci.AddRow(zobowiazanie);

				naleznosc.Kwota = zobowiazanie.Kwota = kaucja.Wysokosc;
				naleznosc.Termin = zobowiazanie.Termin = kaucja.Data;

				if (!string.IsNullOrWhiteSpace(nrZlecenia))
				{
					naleznosc.Features[Nazwy.Cechy.Platnosc.NrZlecenia] = zobowiazanie.Features[Nazwy.Cechy.Platnosc.NrZlecenia] = nrZlecenia;
				}
			}
		}

		private object Generuj(Session session, BasicDocument ewidencjaHandlowego, BasicDocument basic)
		{
			IReadOnlyCollection<Kaucja> kaucje = PobierzKaucje(basic);
			return Generuj(session, basic, kaucje);
		}

		private object Generuj(Session session, BasicDocument dokument, IEnumerable<Kaucja> kaucje)
		{
			string numerPk = NumerPk(dokument);
			DokEwidencji pk = session.GetCore().DokEwidencja.WgNumeruDokumentu[numerPk].SingleOrDefault();

			if (pk == null)
			{
				return Generuj(session, kaucje, numerPk, dokument.Number.Numer.ToString(), dokument);
			}

			return $"Istnieje już PK o numerze {numerPk}.";
		}

		private PKEwidencja Generuj(Session session, IEnumerable<Kaucja> kaucje, string numerPk, string nrZlecenia, BasicDocument nrdok)
		{
			PKEwidencja pk = new PKEwidencja();
			DefinicjaDokumentu definicjaDokumentu = session.GetCore().DefDokumentow.WgSymbolu["PKAZ"];

			using (ITransaction transakcja = session.Logout(true))
			{
				session.GetCore().DokEwidencja.AddRow(pk);
				pk.DataDokumentu = pk.DataEwidencji = pk.DataWplywu = nrdok.DateOfDocument;
				pk.Definicja = definicjaDokumentu;
				pk.NumerDokumentu = numerPk;
				pk.Podmiot = nrdok.BusinessEntity;
				pk.Opis = numerPk;

				NumerPknaFZ(nrdok);
				DodajPlatnosciNaPk(session, pk, kaucje, nrZlecenia);
				Basic.DbTuple.Fields["DokPK"] = pk;
				transakcja.CommitUI();
			}

			return pk;
		}

		private string NumerPk(BasicDocument dokument)
		{

			return $"PKAZ-{Basic.DbTuple.Fields["NumerDokumentu"].ToString()}-{dokument.BusinessEntity.Kod}";
		}

		private string NumerPknaFZ(BasicDocument dokument)
		{
			return $"PKAZ-{Basic.DbTuple.Fields["NumerDokumentu"].ToString()}-{dokument.BusinessEntity.Kod}";
		}

		private struct Kaucja
		{
			public Kaucja(Currency wysokosc, Date data)
			{
				Wysokosc = wysokosc;
				Data = data;
			}

			public Date Data { get; }
			public Currency Wysokosc { get; }
		}
		#region Łączenie z plikiem KSeF
		private void PolaczZPlikKSeF(Row dokument)
		{
			try
			{
				var plikKsef = Basic?.DbTuple?.Fields["PlikKSeF"] as KSeFPlik;
				if (plikKsef == null)
					return;

				if (dokument is DokEwidencji ewidencja)
				{
					SetKSeFPlikDokument(plikKsef, ewidencja);
					SetEwidencjaKSeFData(ewidencja, plikKsef);
				}
				else if (dokument is DokumentHandlowy handlowy)
				{
					SetKSeFPlikDokumentHost(plikKsef, handlowy);
					SetHandlowyKSeFData(handlowy, plikKsef);

					if (handlowy.Ewidencja != null)
					{
						SetKSeFPlikDokument(plikKsef, handlowy.Ewidencja);
						SetEwidencjaKSeFData(handlowy.Ewidencja, plikKsef);
					}
				}
			}
			catch { }
		}

		private void SetKSeFPlikDokument(KSeFPlik plikKsef, DokEwidencji ewidencja)
		{
			try
			{
				var prop = plikKsef.GetType().GetProperty("Dokument",
					BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (prop != null)
				{
					var setter = prop.GetSetMethod(true);
					if (setter != null) { setter.Invoke(plikKsef, new object[] { ewidencja }); return; }
				}
			}
			catch { }

			try
			{
				var prop = plikKsef.GetType().GetProperty("DokumentEwidencja",
					BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (prop != null)
				{
					var setter = prop.GetSetMethod(true);
					if (setter != null) { setter.Invoke(plikKsef, new object[] { ewidencja }); return; }
				}
			}
			catch { }

			try
			{
				var type = plikKsef.GetType();
				var field = type.GetField("_dokument", BindingFlags.NonPublic | BindingFlags.Instance)
						 ?? type.GetField("dokument", BindingFlags.NonPublic | BindingFlags.Instance);
				if (field != null) field.SetValue(plikKsef, ewidencja);
			}
			catch { }
		}

		private void SetKSeFPlikDokumentHost(KSeFPlik plikKsef, DokumentHandlowy handlowy)
		{
			try
			{
				var prop = plikKsef.GetType().GetProperty("DokumentHost",
					BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (prop != null)
				{
					var setter = prop.GetSetMethod(true);
					if (setter != null) { setter.Invoke(plikKsef, new object[] { handlowy }); return; }
				}
			}
			catch { }

			try
			{
				var prop = plikKsef.GetType().GetProperty("DokumentHandlowy",
					BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (prop != null)
				{
					var setter = prop.GetSetMethod(true);
					if (setter != null) { setter.Invoke(plikKsef, new object[] { handlowy }); return; }
				}
			}
			catch { }
		}

		private void SetEwidencjaKSeFData(DokEwidencji ewidencja, KSeFPlik plikKsef)
		{
			try
			{
				string numerKsef = null;
				try { numerKsef = plikKsef.NumerKSeF; } catch { }

				TrySetProperty(ewidencja, "PlikKSeF", plikKsef);

				if (!string.IsNullOrEmpty(numerKsef))
				{
					try
					{
						var prop = ewidencja.GetType().GetProperty("NumerDokumentuKSeF",
							BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
						if (prop != null)
						{
							var setter = prop.GetSetMethod(true);
							if (setter != null) setter.Invoke(ewidencja, new object[] { numerKsef });
						}
					}
					catch { }
				}

				object importExportXml = null;
				try
				{
					var propImportExport = plikKsef.GetType().GetProperty("ImportExportXml");
					if (propImportExport != null)
						importExportXml = propImportExport.GetValue(plikKsef);
				}
				catch { }

				if (importExportXml != null)
				{
					try { var rodzaj = importExportXml.GetType().GetProperty("Rodzaj")?.GetValue(importExportXml); TrySetProperty(ewidencja, "RodzajOperacjiKSeF", rodzaj); } catch { }
					try { var defXml = importExportXml.GetType().GetProperty("DefinicjaXmlNag")?.GetValue(importExportXml); TrySetProperty(ewidencja, "DefinicjaKomunikatuKSeF", defXml); } catch { }
				}

				try { var dataKsef = plikKsef.GetType().GetProperty("DataKSeF")?.GetValue(plikKsef); TrySetProperty(ewidencja, "DataKSeF", dataKsef); } catch { }
				try { var oznaczenie = plikKsef.GetType().GetProperty("OznaczenieKSeF")?.GetValue(plikKsef); TrySetProperty(ewidencja, "OznaczenieKSeF", oznaczenie); } catch { }

				TrySetKSeFExtenderProperty(ewidencja, plikKsef, "QRCodeLink", "LinkWeryfikacyjnyKSeF");
				TrySetKSeFExtenderProperty(ewidencja, plikKsef, "RodzajWidok", "WidokKSeF");

				try { var rodzajKonta = plikKsef.GetType().GetProperty("RodzajKonta")?.GetValue(plikKsef); TrySetProperty(ewidencja, "RodzajKontaKSeF", rodzajKonta); } catch { }

				try
				{
					ewidencja.Features["PlikKSeF"] = plikKsef;
					if (!string.IsNullOrEmpty(numerKsef))
						ewidencja.Features["NumerKSeF"] = numerKsef;
				}
				catch { }
			}
			catch { }
		}

		private void SetHandlowyKSeFData(DokumentHandlowy handlowy, KSeFPlik plikKsef)
		{
			try
			{
				string numerKsef = null;
				try { numerKsef = plikKsef.NumerKSeF; } catch { }

				if (!string.IsNullOrEmpty(numerKsef))
				{
					try
					{
						var prop = handlowy.GetType().GetProperty("NumerDokumentuKSeF",
							BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
						if (prop != null)
						{
							var setter = prop.GetSetMethod(true);
							if (setter != null) setter.Invoke(handlowy, new object[] { numerKsef });
						}
					}
					catch { }
				}

				TrySetProperty(handlowy, "PlikKSeF", plikKsef);

				object importExportXml = null;
				try
				{
					var propImportExport = plikKsef.GetType().GetProperty("ImportExportXml");
					if (propImportExport != null)
						importExportXml = propImportExport.GetValue(plikKsef);
				}
				catch { }

				if (importExportXml != null)
				{
					try { var rodzaj = importExportXml.GetType().GetProperty("Rodzaj")?.GetValue(importExportXml); TrySetProperty(handlowy, "RodzajOperacjiKSeF", rodzaj); } catch { }
					try { var defXml = importExportXml.GetType().GetProperty("DefinicjaXmlNag")?.GetValue(importExportXml); TrySetProperty(handlowy, "DefinicjaKomunikatuKSeF", defXml); } catch { }
				}

				try { var dataKsef = plikKsef.GetType().GetProperty("DataKSeF")?.GetValue(plikKsef); TrySetProperty(handlowy, "DataKSeF", dataKsef); } catch { }
				try { var oznaczenie = plikKsef.GetType().GetProperty("OznaczenieKSeF")?.GetValue(plikKsef); TrySetProperty(handlowy, "OznaczenieKSeF", oznaczenie); } catch { }

				TrySetKSeFExtenderProperty(handlowy, plikKsef, "QRCodeLink", "LinkWeryfikacyjnyKSeF");
				TrySetKSeFExtenderProperty(handlowy, plikKsef, "RodzajWidok", "WidokKSeF");

				try { var rodzajKonta = plikKsef.GetType().GetProperty("RodzajKonta")?.GetValue(plikKsef); TrySetProperty(handlowy, "RodzajKontaKSeF", rodzajKonta); } catch { }

				try
				{
					handlowy.Features["PlikKSeF"] = plikKsef;
					if (!string.IsNullOrEmpty(numerKsef))
						handlowy.Features["NumerKSeF"] = numerKsef;
				}
				catch { }
			}
			catch { }
		}

		private void TrySetProperty(object obj, string propertyName, object value)
		{
			if (obj == null || value == null) return;
			try
			{
				var prop = obj.GetType().GetProperty(propertyName,
					BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				if (prop != null)
				{
					var setter = prop.GetSetMethod(true);
					if (setter != null) { setter.Invoke(obj, new[] { value }); return; }
				}
				if (obj is Row row)
				{
					try { row.Features[propertyName] = value; } catch { }
				}
			}
			catch { }
		}

		private void TrySetKSeFExtenderProperty(object dokument, KSeFPlik plikKsef, string extenderPropertyName, string targetPropertyName)
		{
			try
			{
				var extenderType = AppDomain.CurrentDomain.GetAssemblies()
					.SelectMany(a => { try { return a.GetTypes(); } catch { return Array.Empty<Type>(); } })
					.FirstOrDefault(t => t.Name == "KomunikatKSeFHostExtender");

				if (extenderType != null)
				{
					var prop = extenderType.GetProperty(extenderPropertyName,
						BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);

					if (prop != null)
					{
						object value = null;
						if (prop.GetGetMethod()?.IsStatic == true)
						{
							value = prop.GetValue(null);
						}
						else
						{
							var ctor = extenderType.GetConstructor(new[] { typeof(KSeFPlik) });
							if (ctor != null)
							{
								var instance = ctor.Invoke(new object[] { plikKsef });
								value = prop.GetValue(instance);
							}
						}
						if (value != null) TrySetProperty(dokument, targetPropertyName, value);
					}
				}
			}
			catch { }
		}
		#endregion

	}
}
