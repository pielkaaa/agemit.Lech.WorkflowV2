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
using Soneta.Kasa;
using Soneta.Ksiega;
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
	public class WidokFZ2ViewInfo : ViewInfo
	{
		[Context]
		public Session Session { get; set; }

		Soneta.Workflow.Dms.BasicDocument basic;
		[Context]
		public Soneta.Workflow.Dms.BasicDocument Basic
		{
			get => basic; set => basic = value;

		}

		public WidokFZ2ViewInfo()
		{

			ResourceName = "WidokFZ2";

			InitContext += WidokFZ2ViewInfo_InitContext;

			CreateView += WidokFZ2ViewInfo_CreateView;
		}
		public WidokFZ2ViewInfo(IContainer container) : base(container)
		{
			ResourceName = "WidokFZ2";
		}
		void WidokFZ2ViewInfo_InitContext(object sender, ContextEventArgs args)
		{
			args.Context.TryAdd(() => new WParams(args.Context));
		}

		void WidokFZ2ViewInfo_CreateView(object sender, CreateViewEventArgs args)
		{

			WidokFZ2ViewInfo.WParams parameters;
			if (!args.Context.Get(out parameters))
				return;
			args.View = ViewCreate(parameters);

		}
		public class WParams : ContextBase
		{

			public WParams(Context context) : base(context)
			{

				OkresFT = new FromTo(Date.Today.FirstDayMonth(), Date.Today.LastDayMonth());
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

		}

		protected View ViewCreate(WParams pars)
		{
			var dd = HandelModule.GetInstance(pars.Context.Session);

			var st = HandelModule.GetInstance(pars.Context.Session).DokHandlowe.WgDefinicja;

			View view = dd.DokHandlowe.CreateView();

			if (pars.OkresFT != FromTo.Empty)
				view.Condition &= new FieldCondition.Contain("Data", pars.OkresFT);

			return view;

		}
	}
}
