using System;
using Soneta.Business;
using Soneta.Business.UI;
using agemit.Lech.Workflow;
using Soneta.Core.DbTuples;
using Soneta.Core;
using System.Linq;
using Soneta.Workflow.Dms;
using Soneta.Core.Dms;

[assembly: Worker(typeof(EwidencjaZbozowaProxyWorker), typeof(DbTupleRel))]
namespace agemit.Lech.Workflow
{
    public class EwidencjaZbozowaProxyWorker
    {
        [Context]
        public DbTupleRel EwidencjaZbozowa { get; set; }

    }

}
