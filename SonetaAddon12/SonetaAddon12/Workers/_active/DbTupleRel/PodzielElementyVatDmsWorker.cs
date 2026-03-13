using agemit.Lech.Workflow;
using Soneta.Business;
using Soneta.Core.DbTuples;
using Soneta.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

[assembly: Worker(typeof(PodzielElementyVatDmsWorker), typeof(DbTupleRel))]
namespace agemit.Lech.Workflow
{
    public class PodzielElementyVatDmsWorker
    {
        [Context]
        public Session Session { get; set; }

        [Context]
        public DbTupleRel Element { get; set; }

        public bool IsVisibleAction() => Element != null ? Element.Definicja.Name == "ElementyVat" : false;

        [Action("Podziel elementy VAT wg odliczenia Tak|Nie", Mode = ActionMode.SingleSession | ActionMode.ConfirmSave | ActionMode.Progress, Target = ActionTarget.ToolbarWithText)]
        public object Action()
        {
            using (var trans = Session.Logout(true))
            {
                var FieldDef = (DbTupleFieldDefinition)((Soneta.Business.Runtime.IRuntimeRowDefinition)Element.DbTuple.Definicja).FieldByName("ElementyVat");
                var Rel = new DbTupleRel(Element.DbTuple, FieldDef);
                Session.AddRow(Rel);
                Rel.Host = Element.Host;
                Soneta.Core.Tools.CopyFeatures(Element, Rel, false);
                Rel.Features["Odliczenia"] = ((Element.Features.GetString("Odliczenia")) == "Tak" || (Element.Features.GetString("Odliczenia")) == "Warunkowo") ? "Nie" : "Tak";
                new DokumentPZExtWorker() { DbTupleRel = Rel }.Netto = new Currency(Element.Features.GetCurrency("Netto").Value * 0.5m);
                new DokumentPZExtWorker() { DbTupleRel = Element }.Netto = new Currency(Element.Features.GetCurrency("Netto").Value - Rel.Features.GetCurrency("Netto").Value);
                trans.CommitUI();
            }
            return null;

        }
    }
}
