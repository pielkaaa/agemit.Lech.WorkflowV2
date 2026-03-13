
using Soneta.Business;
using Soneta.Business.UI;
using System;
using System.Linq;
using Soneta.Handel;
using Soneta.Business.App;
using Soneta.Business.Db;
using Soneta.Core;
using Soneta.Core.DbTuples;
using Soneta.CRM;
using Soneta.EwidencjaVat;
using Soneta.Handel.Forms;
using Soneta.Handel.RelacjeDokumentow.Api;
using Soneta.Kadry;
using Soneta.Kasa;
using Soneta.Ksiega;
using Soneta.PulpitHandlowca;
using Soneta.Tools;
using Soneta.Types;
using Soneta.Workflow.Dms;
using Soneta.Zadania;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using agemit.Lech.Workflow.Verifiers;
using Soneta.Core.Dms;

namespace agemit.Lech.Workflow.UI
{
	public class WidokPZViewInfo : ViewInfo
	{
		[Context]
		public Session Session { get; set; }

		Soneta.Workflow.Dms.BasicDocument basic;
		[Context]
		public Soneta.Workflow.Dms.BasicDocument Basic
		{
			get => basic; set
			{
				basic = value; ZatwierdzenieZakupuVerifier.Add(value); ZgodnoscDokumentuZVatVerifier.Add(value);
			}
		}

		public WidokPZViewInfo()
		{

			ResourceName = "WidokPZ";

			InitContext += WidokPZViewInfo_InitContext;

			CreateView += WidokPZViewInfo_CreateView;
		}

		void WidokPZViewInfo_InitContext(object sender, ContextEventArgs args)
		{
			if (!args.Context.Contains(typeof(WParams)))
				args.Context.Set(new WParams(args.Context, Basic));

		}

		public class WParams : ContextBase
		{

			public WParams(Context context, Soneta.Workflow.Dms.BasicDocument basicDocument) : base(context)
			{
				Basic = basicDocument;
				OkresFT = FromTo.Month(basicDocument.Date);
			}

			DokumentHandlowy dokument;
			[Caption("Dokument"), Priority(11)]
			public DokumentHandlowy Dokument2
			{
				get => dokument;

				set
				{
					if (new _RefTuplesWorker() { Guided = value }.RefTuplesCount > 0)
					{
						if (BusApplication.Instance.Is365)
						{
							new MessageBoxInformation
							{

								Text = "Wybrana PZ posiada już podpięty dokument",
								Type = MessageBoxInformationType.Error
							};
						}
						else
						{
							MessageBoxProvider.GetMessageBoxService(Session).Show("Wybrany dokument posiada już podpięty dokument");
						}
					}
					else
						dokument = value; OnChanged();
				}
			}
			private Soneta.Workflow.Dms.BasicDocument Basic { get; set; }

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

						string documentType = Basic.DbTuple.Fields["TypDokumentuKosztowego"].ToString();
						string symbol1;

						if (documentType == "Zakup RR")
						{
							symbol1 = "PZ RR 2";

						}
						else if ((bool)Basic.DbTuple.Fields["Korekta"])
						{

							symbol1 = "KPZ 2";
						}
						else
						{
							symbol1 = "PZ 2";
						}

						_def = symbol1;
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

			public object GetListDokument2()
			{

				View view = Session.GetHandel().DokHandlowe.NumerWgNumeruDokumentu.CreateView();
				view.Condition &= new FieldCondition.Equal("Kontrahent", Kontrahent2);
				view.Condition &= new FieldCondition.Equal("Definicja.Symbol", Definicja);
				view.Condition &= new FieldCondition.GreaterEqual("Data", OkresFT.From) & new FieldCondition.LessEqual("Data", OkresFT.To);
				LookupInfo.Item item = new LookupInfo.ViewItem(view, new PathPropertyInfo[]
				{
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Symbol"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Obcy.Numer"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Pelny")
				});

				item.ViewInfoType = Type.GetType(("agemit.Lech.Workflow.UI.WidokPZViewInfo,agemit.Lech.Workflow"));
				return item;
			}

		}
		void WidokPZViewInfo_CreateView(object sender, CreateViewEventArgs args)
		{
			var cond = RowCondition.Empty;

			WParams parameters;
			if (args.Context.Get(out parameters))
			{
				if (parameters.Kontrahent2 != null)
					cond &= new FieldCondition.Equal("Kontrahent", parameters.Kontrahent2);
				if (parameters.Definicja != null)
					cond &= new FieldCondition.Equal("Definicja", parameters.Definicja);
				if (parameters.OkresFT != FromTo.Empty)
					cond &= new FieldCondition.GreaterEqual("Data", parameters.OkresFT.From) & new FieldCondition.LessEqual("Data", parameters.OkresFT.To);
			}

			args.View.Condition = cond;
			args.View = HandelModule.GetInstance(args.Session).DokHandlowe.CreateView();
		}
		protected View ViewCreate(WParams pars)
		{
			var st = HandelModule.GetInstance(pars.Context.Session).DokHandlowe.WgDefinicja;

			View view = st.CreateView();
			return view;

		}
		public bool IsVisibleZasobyViewInfo2 => false;

		public bool IsVisibleDodajPZ => false;

		public bool IsVisibleDodajMPK => false;
	}
}
