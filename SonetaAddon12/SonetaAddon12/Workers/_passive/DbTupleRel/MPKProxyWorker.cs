using System;
using Soneta.Business;
using Soneta.Business.UI;
using agemit.Lech.Workflow;
using Soneta.Core.DbTuples;
using Soneta.Core;

[assembly: Worker(typeof(MPKProxyWorker), typeof(DbTupleRel))]
namespace agemit.Lech.Workflow
{
    public class MPKProxyWorker
    {
        [Context]
        public DbTupleRel MPK { get; set; }

        public IGuidedRow MPKHost
        {
            get => MPK.Host;
            set => MPK.Host = value;
        }

        public object GetListMPKHost() => MPK?.Definicja.Name == "MPK" ? Soneta.Ksiega.ElemSlownikow.GetElementySlownikaLookup(MPK.Session, "MPK") : null;

    }

}
