using System;
using Soneta.Business;
using Soneta.Business.UI;
using agemit.Lech.Workflow;
using Soneta.Core.DbTuples;
using Soneta.Core;
using Soneta.Kadry;
using System.Linq;
using System.Collections.Generic;
using Soneta.Business.App;
using Soneta.Business.Db;

[assembly: Worker(typeof(KierownicyProxyWorker), typeof(DbTupleRel))]

namespace agemit.Lech.Workflow
{
	public class KierownicyProxyWorker
	{

		[Context]
		public DbTupleRel Kierownicy { get; set; }

		[Context]
		public Session Session { get; set; }

		public IGuidedRow KierownicyHost
		{
			get => Kierownicy.Host;
			set => Kierownicy.Host = value;
		}

		public Operator Pracownik => KierownicyHost is Operator ? KierownicyHost as Operator : null;
		public object GetListKierownicyHost() => Kierownicy.Session.GetBusiness().Operators.ByName.ToList();

	}

}
