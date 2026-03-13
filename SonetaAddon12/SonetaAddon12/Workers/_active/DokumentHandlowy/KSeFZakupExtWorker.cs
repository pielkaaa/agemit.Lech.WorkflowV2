using Soneta.Business;
using Soneta.Business.Db;
using Soneta.Core;
using Soneta.Handel;
using Soneta.Workflow.Dms;
using System;
using System.Linq;
using System.Reflection;

[assembly: Worker(typeof(agemit.Lech.Workflow.KSeFZakupExtWorker), typeof(DokumentHandlowy))]
namespace agemit.Lech.Workflow
{
    public class KSeFZakupExtWorker
    {
        [Context]
        public Session Session { get; set; }

        [Context]
        public DokumentHandlowy Dokument { get; set; }

        private KSeFPlik _cachedPlik;
        private bool _plikSearched;

        private KSeFPlik GetPlikKSeF()
        {
            if (_plikSearched) return _cachedPlik;
            _plikSearched = true;

            try
            {
                if (Dokument == null) return null;

                try
                {
                    var plik = Dokument.Features["PlikKSeF"] as KSeFPlik;
                    if (plik != null) { _cachedPlik = plik; return plik; }
                }
                catch { }

                try
                {
                    var ewidencja = Dokument.Ewidencja;
                    if (ewidencja != null)
                    {

                        try
                        {
                            var prop = ewidencja.GetType().GetProperty("PlikKSeF");
                            if (prop != null)
                            {
                                var plik = prop.GetValue(ewidencja) as KSeFPlik;
                                if (plik != null) { _cachedPlik = plik; return plik; }
                            }
                        }
                        catch { }

                        try
                        {
                            var plik = ewidencja.Features["PlikKSeF"] as KSeFPlik;
                            if (plik != null) { _cachedPlik = plik; return plik; }
                        }
                        catch { }
                    }
                }
                catch { }

                try
                {
                    var basic = Dokument.Features["Basic"] as BasicDocument;
                    if (basic != null)
                    {
                        var plik = basic.DbTuple?.Fields["PlikKSeF"] as KSeFPlik;
                        if (plik != null) { _cachedPlik = plik; return plik; }
                    }
                }
                catch { }

                try
                {
                    var ewidencja = Dokument.Ewidencja;
                    if (ewidencja != null)
                    {
                        var basic = ewidencja.Features["Basic"] as BasicDocument;
                        if (basic != null)
                        {
                            var plik = basic.DbTuple?.Fields["PlikKSeF"] as KSeFPlik;
                            if (plik != null) { _cachedPlik = plik; return plik; }
                        }
                    }
                }
                catch { }
            }
            catch { }
            return null;
        }

        public bool IsVisible
        {
            get
            {
                try { return GetPlikKSeF() != null; }
                catch { return false; }
            }
        }

        public string NumerKSeF
        {
            get
            {
                try { return GetPlikKSeF()?.NumerKSeF; }
                catch { return null; }
            }
        }

        public string NumerKsef => NumerKSeF;

        public string DataKSeF
        {
            get
            {
                try
                {
                    var plik = GetPlikKSeF();
                    if (plik == null) return null;
                    var prop = plik.GetType().GetProperty("DataKSeF");
                    return prop?.GetValue(plik)?.ToString();
                }
                catch { return null; }
            }
        }

        public string StatusKSeF
        {
            get
            {
                try
                {
                    var plik = GetPlikKSeF();
                    if (plik == null) return null;
                    var prop = plik.GetType().GetProperty("Status");
                    return prop?.GetValue(plik)?.ToString();
                }
                catch { return null; }
            }
        }

        public string NumerFVZ
        {
            get
            {
                try
                {

                    var basic = Dokument?.Features["Basic"] as BasicDocument;
                    if (basic != null) return basic.Number?.NumerPelny;

                    return Dokument?.Ewidencja?.NumerDodatkowy;
                }
                catch { return null; }
            }
        }

        public KSeFPlik PlikKSeF => GetPlikKSeF();

        public string XmlKSeF
        {
            get
            {
                try
                {
                    var plik = GetPlikKSeF();
                    if (plik == null) return null;
                    var propIex = plik.GetType().GetProperty("ImportExportXml");
                    if (propIex == null) return null;
                    var iex = propIex.GetValue(plik);
                    if (iex == null) return null;
                    var propXml = iex.GetType().GetProperty("Xml");
                    return propXml?.GetValue(iex)?.ToString();
                }
                catch { return null; }
            }
        }

        public string RodzajOperacji
        {
            get
            {
                try
                {
                    var plik = GetPlikKSeF();
                    if (plik == null) return null;
                    var propIex = plik.GetType().GetProperty("ImportExportXml");
                    var iex = propIex?.GetValue(plik);
                    if (iex == null) return null;
                    return iex.GetType().GetProperty("Rodzaj")?.GetValue(iex)?.ToString();
                }
                catch { return null; }
            }
        }

        public object DefinicjaKomunikatu
        {
            get
            {
                try
                {
                    var plik = GetPlikKSeF();
                    if (plik == null) return null;
                    var propIex = plik.GetType().GetProperty("ImportExportXml");
                    var iex = propIex?.GetValue(plik);
                    if (iex == null) return null;
                    return iex.GetType().GetProperty("DefinicjaXmlNag")?.GetValue(iex);
                }
                catch { return null; }
            }
        }
    }
}
