using agemit.Lech.Workflow.UI;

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
	public class WidokFZViewInfo : ViewInfo
	{
		[Context]
		public Session Session { get; set; }

		Soneta.Workflow.Dms.BasicDocument basic;
		[Context]
		public Soneta.Workflow.Dms.BasicDocument Basic
		{
			get => basic; set => basic = value;

		}

		private ViewInfo zasobyViewInfo3;
		public ViewInfo ZasobyViewInfo3
		{
			get
			{
				if (zasobyViewInfo3 == null)
				{
					ViewInfo viewInfo = new ViewInfo();

					viewInfo.CreateView += (sender, args) => args.DataSource = Session.GetHandel().DokHandlowe;
					zasobyViewInfo3 = viewInfo;
				}
				return zasobyViewInfo3;
			}
		}
		public WidokFZViewInfo()
		{

			ResourceName = "WidokFZ";

			InitContext += WidokFZViewInfo_InitContext;

			CreateView += WidokFZViewInfo_CreateView;
		}

		void WidokFZViewInfo_InitContext(object sender, ContextEventArgs args)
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

				set => dokument = value;

			}
			private Soneta.Workflow.Dms.BasicDocument Basic { get; set; }

			private Kontrahent kont;

			[Hidden]
			public Kontrahent Kontrahent2
			{
				get;

				set;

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
						string symbol1 = "";

						if (documentType == "ZakupEwidencja")
						{
							symbol1 = "FZ";

						}
						else if ((bool)Basic.DbTuple.Fields["Korekta"])
						{

							symbol1 = "FZK";
						}

					}
					_def = "FZ";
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

				view.Condition &= new FieldCondition.Equal("Definicja.Symbol", Definicja);

				view.Condition &= new FieldCondition.GreaterEqual("Data", OkresFT.From) & new FieldCondition.LessEqual("Data", OkresFT.To);
				LookupInfo.Item item = new LookupInfo.ViewItem(view, new PathPropertyInfo[]
				{
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Symbol"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Obcy.Numer"),
				   new PathPropertyInfo(typeof(DokumentHandlowy), "Numer.Pelny")
				});

				item.ViewInfoType = Type.GetType(("agemit.Lech.Workflow.UI.WidokFZViewInfo,agemit.Lech.Workflow"));
				return item;
			}

		}
		void WidokFZViewInfo_CreateView(object sender, CreateViewEventArgs args)
		{

			var cond = RowCondition.Empty;

			WParams parameters;
			if (args.Context.Get(out parameters))
			{

				if (parameters.Definicja != null)
					cond &= new FieldCondition.Equal("Definicja", parameters.Definicja);
				if (parameters.OkresFT != FromTo.Empty)
					cond &= new FieldCondition.GreaterEqual("Data", parameters.OkresFT.From) & new FieldCondition.LessEqual("Data", parameters.OkresFT.To);
			}

			args.View = HandelModule.GetInstance(args.Session).DokHandlowe.CreateView();
		}
		protected View ViewCreate(WParams pars)
		{
			var st = HandelModule.GetInstance(pars.Context.Session).DokHandlowe.WgDefinicja;

			View view = st.CreateView();
			return view;

		}

	}
}