using System;
using Soneta.Business;
using Soneta.Business.UI;
using agemit.Lech.Workflow;
using Soneta.Core.DbTuples;
using Soneta.Core;
using Soneta.Types;

[assembly: Worker(typeof(DokumentPZExtWorker), typeof(DbTupleRel))]
namespace agemit.Lech.Workflow
{
    public class DokumentPZExtWorker
    {
        [Context]
        public DbTupleRel DbTupleRel { get; set; }

        private DefinicjaStawkiVat definicjaStawkiVat => DbTupleRel.Host as DefinicjaStawkiVat;
        public Currency Netto { get => DbTupleRel.Features.GetCurrency("Netto"); set { DbTupleRel.Features["Netto"] = value; if(definicjaStawkiVat != null) NettoOnSet(value); } }

        private void NettoOnSet(Currency value)
        {
            Currency newBrutto = value + (value * definicjaStawkiVat.Stawka.Procent);
            DbTupleRel.Features["Brutto"] = newBrutto;
            DbTupleRel.Features["Vat"] = newBrutto - value;
        }

        public Currency Brutto { get => DbTupleRel.Features.GetCurrency("Brutto"); set { DbTupleRel.Features["Brutto"] = value; if (definicjaStawkiVat != null) BruttoOnSet(value); } }

        private void BruttoOnSet(Currency value)
        {
            Currency newNetto = value / (Percent.Hundred + definicjaStawkiVat.Stawka.Procent);
            DbTupleRel.Features["Netto"] = newNetto;
            DbTupleRel.Features["Vat"] = value - newNetto;
        }

        public Currency Vat { get => DbTupleRel.Features.GetCurrency("Vat"); set { DbTupleRel.Features["Vat"] = value; if (definicjaStawkiVat != null) VatOnSet(value); } }

        private void VatOnSet(Currency value)
        {
            Currency newBrutto = (Currency)DbTupleRel.Features["Netto"] + value;
            DbTupleRel.Features["Brutto"] = newBrutto;
        }

    }

}
