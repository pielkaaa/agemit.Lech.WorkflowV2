using PolaczKSeF;
using Soneta.Business;
using Soneta.Business.UI;
using Soneta.Core;
using Soneta.Core.DbTuples;
using Soneta.EwidencjaVat;
using Soneta.Handel;
using Soneta.Workflow.Dms;
using System;

[assembly: Worker(typeof(PolaczKSeFWorker), typeof(DbTupleRel))]

namespace PolaczKSeF
{
	public class PolaczKSeFWorker
	{

		public object PolaczPlikKSeF(dynamic ewi, Context context, Session session)
		{

			var host = ewi as Soneta.Core.IKomunikatKSeFHost;

			if (!(ewi is Soneta.Core.IKomunikatKSeFHost komunikatHost))
			{
				return "Dokument nie obsługuje KSeF";
			}

			var wrk = new Soneta.KSeF.Workers.KSeFPolaczZXmlWorker();
			using (var t = session.Logout(true))
			{

				wrk.KomunikatHost = ewi;
				wrk.Params = new Soneta.KSeF.Workers.KSeFPolaczZXmlWorkerParams(context)
				{
					PlikXml = (ewi?.Features["Basic"] as BasicDocument)?.DbTuple?.Fields["PlikKSeF"] as Soneta.Core.KSeFPlik
				};

				t.CommitUI();

			}
			return wrk.Polacz();
		}
	}
}
