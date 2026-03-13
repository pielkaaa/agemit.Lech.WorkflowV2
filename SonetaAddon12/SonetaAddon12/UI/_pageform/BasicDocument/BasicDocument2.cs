using agemit.Lech.Workflow.UI;
using Soneta.Business;
using Soneta.Business.App;
using Soneta.Workflow.Dms;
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
using Soneta.Zadania;
using Soneta.Zadania.Budzetowanie;
using Svg;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

[assembly: Worker(typeof(BasicDocument2))]

namespace agemit.Lech.Workflow.UI
{
	public partial class BasicDocument2
	{
		[Context]
		public BasicDocument Basic { get; set; }

		[Context]
		public Session Session { get; set; }

		[Context]
		public Login Login { get; set; }

		public string TypDokumentuKosztowego { get => Basic.DbTuple.Fields["TypDokumentuKosztowego"].ToString(); set => Basic.DbTuple.Fields["TypDokumentuKosztowego"] = value; }
		public object GetListTypDokumentuKosztowego() => new WorkflowSettings() { Session = Session }?.TypyDokumentKosztowychDlaFaktury2Workflow.Split(',');

	}
}
