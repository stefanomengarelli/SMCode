/*  ===========================================================================
 *  
 *  File:       Macros.cs
 *  Version:    2.4.4
 *  Date:       November 2026
 *  Author:     Stefano Mengarelli  
 *  E-mail:     info@stefanomengarelli.it
 *  
 *  Copyright (C) 2010-2026 by Stefano Mengarelli - All rights reserved - Use, 
 *  permission and restrictions under license.
 *
 *  SMCode application class: macros management.
 *  
 *  ===========================================================================
 */

using System;
using System.Text;

namespace SMCodeSystem
{

    /* */

    /// <summary>SMCode application class: macros management.</summary>
    public partial class SMCode
    {

        /* */

        #region Properties

        /*  ===================================================================
         *  Properties
         *  ===================================================================
         */

        /// <summary>Get or set macro date format.</summary>
        public string MacroDateFormat { get; set; } = "yyyy-MM-dd";

        /// <summary>Get or set macro field prefix.</summary>
        public string MacroFieldPrefix { get; set; } = "";

        /// <summary>Get or set macro field suffix.</summary>
        public string MacroFieldSuffix { get; set; } = "";

        /// <summary>Get or set macro ignore case mode.</summary>
        public bool MacroIgnoreCase { get; set; } = true;

        /// <summary>Get or set macro max length (default 64).</summary>
        public int MacroMaxLength { get; set; } = 64;

        /// <summary>Get or set macro prefix (default %%).</summary>
        public string MacroPrefix { get; set; } = "%%";

        /// <summary>Get or set macro suffix (default %%).</summary>
        public string MacroSuffix { get; set; } = "%%";

        #endregion

        /* */

        #region Methods

        /*  ===================================================================
         *  Methods
         *  ===================================================================
         */

        /// <summary>Return next macro in value and related macro name, or -1 if not found.</summary>
        public int FindMacro(string _Value, ref string _Macro, int _Start = 0)
        {
            int r = -1, l, j;
            _Macro = "";
            if ((_Value != null) && (MacroPrefix != null) && (MacroSuffix != null) && (_Start > -1))
            {
                if ((_Value.Length > 0) && (MacroPrefix.Length > 0) && (MacroSuffix.Length > 0) && (_Start < _Value.Length))
                {
                    r = _Value.IndexOf(MacroPrefix, _Start);
                    if (r > -1)
                    {
                        j = _Value.IndexOf(MacroSuffix, r + MacroPrefix.Length);
                        if (j > -1)
                        {
                            l = j - r - MacroPrefix.Length;
                            if ((l > 0) && (l <= MacroMaxLength))
                            {
                                _Macro = _Value.Substring(r + MacroPrefix.Length, l);
                                if (_Macro.IndexOf(' ') > -1) _Macro = "";
                            }
                            if (_Macro.Length < 1) r = FindMacro(_Value, ref _Macro, j);
                        }
                        else r = -1;
                    }
                }
            }
            return r;
        }

        /// <summary>Return true if value contains macros, false otherwise.</summary>
        public bool HasMacros(string _Value)
        {
            string macro = "";
            return FindMacro(_Value, ref macro) > -1;
        }

        /// <summary>Returns dictionary with system macros.
        /// APPLPATH   = application path
        /// COMMPATH   = common path
        /// DATAPATH   = data path
        /// DATE       = current date
        /// DESKPATH   = user desktop path
        /// DOCSPATH   = common documents path
        /// EXECNAME   = executable name without extension
        /// EXECPATH   = executable path
        /// MACHINE    = current PC name
        /// MYDOCSPATH = user documents path
        /// TEMPPATH   = application temporary files path
        /// TIME       = current time
        /// USER       = application logged user name
        /// USERID     = application logged user id
        /// USERFIRSTNAME = application logged user first name
        /// USERLASTNAME  = application logged user last name
        /// USERBIRTHDATE = application logged user birth date
        /// USERSEX    = application logged user sex
        /// USERTAXCODE   = application logged user tax code
        /// USERTEXT   = application logged user text
        /// SYSUSER    = system logged user id
        /// VERSION    = application version
        /// </summary>
        public SMDictionary Macros(bool _IncludeSystemMacros = true)
        {
            DateTime now = DateTime.Now;
            SMDictionary macros = new SMDictionary(this);
            // if default macros dictionary is not defined, create it with current system values
            if (_IncludeSystemMacros)
            {
                macros.Add("applpath", FixPath(ApplicationPath));
                macros.Add("commpath", FixPath(CommonPath));
                macros.Add("datapath", FixPath(DataPath));
                macros.Add("deskpath", FixPath(DesktopPath));
                macros.Add("docspath", FixPath(DocumentsPath));
                macros.Add("execname", FixPath(ExecutableName));
                macros.Add("execpath", FixPath(ExecutablePath));
                macros.Add("machine", Machine());
                macros.Add("mydocspath", FixPath(UserDocumentsPath));
                macros.Add("temppath", FixPath(TempPath));
                macros.Add("sysuser", SystemUser());
                macros.Add("version", ExtractVersion(Version, 4, -1));
            }
            // add user macros
            macros.Merge(User.Macros(false));
            // add date and time macros
            macros.Set("date", ToStr(now, false));
            macros.Set("time", now.ToString("HH:mm:ss"));
            // return macros
            return macros;
        }

        /// <summary>Returns dictionary with system and database macros.
        /// DBHOST     = database host
        /// DATABASE   = database name
        /// DBPATH     = data path
        /// DBUSER     = database user name
        /// DBPASSWORD = database user password
        /// MDBPATH    = access mdb database path
        /// DBTIMEOUT  = database connection timeout
        /// DBCMDTOUT  = database command timeout
        /// </summary>
        public SMDictionary Macros(SMDatabase _Database, bool _IncludeSystemMacros = true)
        {
            string ext;
            SMDictionary macros = Macros(_IncludeSystemMacros);
            if (_Database != null)
            {
                macros.Set("dbhost", _Database.Host);
                macros.Set("database", _Database.Database);
                macros.Set("dbpath", _Database.Path);
                macros.Set("dbuser", _Database.User);
                macros.Set("dbpassword", _Database.Password);
                ext = FileExtension(_Database.Database).Trim();
                if (ext.Length < 1) ext = "mdb";
                macros.Set("mdbpath", Combine(_Database.Path, _Database.Database, ext));
                macros.Set("dbtimeout", _Database.ConnectionTimeout.ToString());
                macros.Set("dbcmdtout", _Database.CommandTimeout.ToString());
            }
            return macros;
        }

        /// <summary>Returns dictionary with system, database and dataset fields macros.</summary>
        public SMDictionary Macros(SMDataset _Dataset, bool _IncludeBlobMacros = false, bool _IncludeDatabaseMacros = true, bool _IncludeSystemMacros = true)
        {
            int i;
            SMDictionary macros;
            if (_IncludeDatabaseMacros && (_Dataset != null)) macros = Macros(_Dataset.Database, _IncludeSystemMacros);
            else macros = Macros(_IncludeSystemMacros);
            if (_Dataset != null)
            {
                if (_Dataset.DataReady())
                {
                    for (i = 0; i < _Dataset.Columns.Count; i++)
                    {
                        macros.Set(MacroFieldPrefix + _Dataset.Columns[i].ColumnName + MacroFieldSuffix, _Dataset.FieldMacro(i));
                    }
                }
            }
            return macros;
        }

        /// <summary>Replace value index macros with related values (eg. %%0%%, %%1%%).</summary>
        public string ParseMacro(string _Value, string[] _Values)
        {
            int i = 0;
            if (_Value != null)
            {
                if ((_Values != null) && (_Value.Length > MacroPrefix.Length))
                {
                    if (_Value.IndexOf(MacroPrefix) > -1)
                    {
                        while (i < _Values.Length)
                        {
                            _Value = Replace(_Value, MacroPrefix + i.ToString() + MacroSuffix, _Values[i], MacroIgnoreCase);
                            i++;
                        }
                    }
                }
                return _Value;
            }
            else return "";
        }

        /// <summary>Return value with macros replacement.</summary>
        public string ParseMacro(string _Value, SMDictionary _Macros = null, SMDataset _Dataset = null, string[] _Values = null, bool _IncludeBlobMacros = false)
        {
            int i, j, p = 0;
            string macro = "";
            StringBuilder r = new StringBuilder();
            // create macros dictionary if not specified
            if (_Macros == null) _Macros = Macros();
            // add dataset macros if specified
            if (_Dataset != null) _Macros = Macros(_Dataset, _IncludeBlobMacros);
            // parse value with macros
            i = 0;
            while (i > -1)
            {
                i = FindMacro(_Value, ref macro, p);
                if ((i > -1) && (p < _Value.Length))
                {
                    r.Append(_Value, p, i - p);
                    if ((macro.Length > 0) 
                        && (macro.Length <= MacroMaxLength) 
                        && (macro.IndexOf(' ') < 0)
                        && (macro.IndexOf('\t') < 0)
                        && (macro.IndexOf('\n') < 0)
                        && (macro.IndexOf('\r') < 0)
                        )
                    {
                        if ((_Values != null) && IsDigits(macro))
                        {
                            j = ToInt(macro, -1);
                            if ((j > -1) && (j < _Values.Length)) r.Append(_Values[j]);
                            else r.Append(_Macros.Get(macro));
                        }
                        else r.Append(_Macros.Get(macro));
                        p = i + MacroPrefix.Length + macro.Length + MacroSuffix.Length;
                    }
                    else
                    {
                        r.Append(_Value, i, MacroPrefix.Length);
                        p = i + MacroPrefix.Length;
                    }
                }
                else r.Append(_Value, p, _Value.Length - p);
            }
            // return value
            return r.ToString();
        }

        #endregion

        /* */

    }

    /* */

}
