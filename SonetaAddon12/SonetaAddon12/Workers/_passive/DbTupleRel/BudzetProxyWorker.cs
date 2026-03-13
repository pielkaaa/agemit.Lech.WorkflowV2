using agemit.Lech.Workflow;
using Soneta.Business;
using Soneta.Business.UI;
using Soneta.Core.DbTuples;
using Soneta.Zadania;
using System;
using System.Linq;

[assembly: Worker(typeof(BudzetProxyWorker), typeof(DbTupleRel))]

namespace agemit.Lech.Workflow
{
	public class BudzetProxyWorker
	{

		[Context]
		public DbTupleRel Budzet { get; set; }

		public IGuidedRow BudzetHost
		{
			get => Budzet.Host;
			set => Budzet.Host = value;
		}

		public object GetListBudzetHost() => Budzet.Session.GetZadania().PozycjeBudzProj.WgBudzetProjektu;

	}

}
