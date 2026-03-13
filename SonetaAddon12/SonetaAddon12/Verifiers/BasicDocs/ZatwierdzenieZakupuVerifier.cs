using Soneta.Business;
using Soneta.Handel;
using Soneta.Types;
using Soneta.Workflow.Dms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace agemit.Lech.Workflow.Verifiers
{
    public class ZatwierdzenieZakupuVerifier : RowVerifier
    {
        public ZatwierdzenieZakupuVerifier(BasicDocument row) : base(row) { }
        protected override bool IsAccept(object data, string property, VerifierAction action)
        {
            return data == Row && action == VerifierAction.AcceptRow;
        }
        public override string Description => "Zakup nie został zatwierdzony";

        protected override bool IsValid()
        {
            if (Row != null)
                if ((Row as BasicDocument).DbTuple != null)
                    if((Row as BasicDocument).DbTuple.Definicja.Symbol == "FVZ")
                        if ((Row as BasicDocument).DbTuple.Fields["DokumentHandlowy"] != null)
                            if (((Row as BasicDocument).DbTuple.Fields["DokumentHandlowy"] as DokumentHandlowy).Stan != StanDokumentuHandlowego.Zatwierdzony)
                                return false;
            return true;
        }

        public override VerifierType Type => VerifierType.Warning;

        public static void Add(BasicDocument model)
        {
            model?.Session.Verifiers.Add(new ZatwierdzenieZakupuVerifier(model));
        }
    }
}
