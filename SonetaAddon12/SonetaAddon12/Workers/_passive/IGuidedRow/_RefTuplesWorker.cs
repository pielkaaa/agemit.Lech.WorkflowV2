using System;
using Soneta.Business;
using Soneta.Business.UI;
using agemit.Lech.Workflow;
using Soneta.Core;

[assembly: Worker(typeof(_RefTuplesWorker), typeof(IGuidedRow))]
namespace agemit.Lech.Workflow
{
    public class _RefTuplesWorker
    {
        [Context]
        public IGuidedRow Guided { get; set; }

        public SubTable RefTuples => Guided.Session.GetCore().TuplesRelations.WgHost[Guided];

        public int RefTuplesCount => RefTuples.Count;
    }

}
