using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using cwLanguage;
using cwOPTDEF;
using cwUDTDEF;

namespace cwIDFUDT;

public class clsIDFUDT
{
	private clsImportError[] objErrors;

	private int ErrorCount;

	private bool lErrorEncountered;

	private string DecDel;

	private const double UnitsThou = 0.0254;

	private const double UnitsMM = 1.0;

	private const double UnitsInch = 25.4;

	private string DecimalSymbol => CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;

	private string ThousandSeparator => CultureInfo.CurrentCulture.NumberFormat.NumberGroupSeparator;

	public clsIDFUDT()
	{
		ErrorCount = 0;
		lErrorEncountered = false;
	}

	[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
	public clsECADRevisions IDFFiletoUDT(string BrdNameIn, string LibNameIn, ref bool ErrorEncountered, ref clsImportError[] ErrorInfo)
	{
		clsECADRevisions objRevisions = new clsECADRevisions();
		clsBoard clsBoard = null;
		clsExtrusion clsExtrusion = null;
		clsComponent clsComponent = null;
		clsInstance clsInstance = null;
		clsKeepout clsKeepout = null;
		clsInstance clsInstance2 = null;
		clsExtrusion clsExtrusion2 = null;
		clsHole clsHole = null;
		clsLineSegment clsLineSegment = null;
		string text = "";
		string[] array = null;
		string text2 = "";
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		double num4 = 1.0;
		bool flag = false;
		checked
		{
			clsECADRevisions result;
			try
			{
				num2 = 1;
				num3 = 0;
				bool flag2 = false;
				lErrorEncountered = false;
				DecDel = DecimalSymbol;
				if (Operators.CompareString(FileSystem.Dir(BrdNameIn), "", TextCompare: false) == 0)
				{
					AddError(clsImportError.enumCodes.ecNO_BOARD_FILE, clsImportError.enumSeverity.eCRITICAL, 0, "");
					goto IL_29e3;
				}
				if (!GetComponents(ref objRevisions, LibNameIn))
				{
					goto IL_29e3;
				}
				objRevisions.ECADFilePath = NameOnly(BrdNameIn);
				objRevisions.ECADLibraryFilePath = NameOnly(LibNameIn);
				StreamReader streamReader = OpenIdfStreamReader(BrdNameIn, clsOptions.Instance.IDFEncoding);
				using (streamReader)
				{
					double x = default(double);
					double y = default(double);
					clsExtrusion.enmZdefinition zMinDef = default(clsExtrusion.enmZdefinition);
					clsExtrusion.enmZdefinition zMaxDef = default(clsExtrusion.enmZdefinition);
					int zMinLayer = default(int);
					int zMaxLayer = default(int);
					bool onTop = default(bool);
					double zMaxOffset = default(double);
					bool Found = default(bool);
					while (true)
					{
						byte ReturnCode = 1;
						while (ReturnCode != 0)
						{
							text = streamReader.ReadLine();
							if (text == null)
							{
								break;
							}
							array = GetRecords(text, ref ReturnCode);
						}
						switch (array[0].ToUpper())
						{
						case ".HEADER":
							text2 = array[0].ToUpper();
							num3 = 0;
							num = 0;
							flag2 = true;
							break;
						case ".BOARD_OUTLINE":
						case ".END_BOARD_OUTLINE":
						case ".PANEL_OUTLINE":
						case ".END_PANEL_OUTLINE":
						case ".ROUTE_OUTLINE":
						case ".PLACE_KEEPOUT":
						case ".VIA_KEEPOUT":
						case ".ROUTE_KEEPOUT":
						case ".PLACE_REGION":
						case ".OTHER_OUTLINE":
						case ".PLACE_OUTLINE":
						case ".DRILLED_HOLES":
						case ".PLACEMENT":
						case ".NOTES":
						case ".END_PLACE_KEEPOUT":
						case ".END_PLACE_OUTLINE":
						case ".END_PLACE_REGION":
							text2 = array[0].ToUpper();
							num3 = 0;
							num = 0;
							break;
						case ".END_HEADER":
						case ".END_ROUTE_OUTLINE":
						case ".END_VIA_KEEPOUT":
						case ".END_ROUTE_KEEPOUT":
						case ".END_OTHER_OUTLINE":
						case ".END_DRILLED_HOLES":
						case ".END_PLACEMENT":
						case ".END_NOTES":
							text2 = "";
							num = 0;
							break;
						default:
							num++;
							if (num != 1)
							{
								break;
							}
							if (objRevisions.SourceFormat == clsECADRevisions.eSourceFormat.IDF2)
							{
								if ((Operators.CompareString(text2, ".VIA_KEEPOUT", TextCompare: false) == 0) | (Operators.CompareString(text2, ".ROUTE_OUTLINE", TextCompare: false) == 0) | (Operators.CompareString(text2, ".PLACE_OUTLINE", TextCompare: false) == 0) | (Operators.CompareString(text2, ".PLACE_REGION", TextCompare: false) == 0))
								{
									num = 2;
								}
							}
							else if (Operators.CompareString(text2, ".VIA_KEEPOUT", TextCompare: false) == 0)
							{
								num = 2;
							}
							break;
						}
						if (!flag2)
						{
							AddError(clsImportError.enumCodes.ecMISSING_HEADER, clsImportError.enumSeverity.eCRITICAL, 0, "");
							break;
						}
						switch (text2)
						{
						case ".HEADER":
							if (num == 1)
							{
								if (Information.UBound(array) == 4)
								{
									objRevisions.FileType = Strings.UCase(array[0]);
									if ((Operators.CompareString(array[1], "2.0", TextCompare: false) == 0) | (Operators.CompareString(array[1], "2,0", TextCompare: false) == 0))
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF2;
									}
									else
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF3;
									}
									objRevisions.SourceAppName = array[2];
									objRevisions.objECAD.CreationDate = array[3];
									objRevisions.BoardFileVersion = Conversions.ToInteger(array[4]);
								}
								else if (Information.UBound(array) == 5)
								{
									objRevisions.FileType = Strings.UCase(array[0]);
									if ((Operators.CompareString(array[1], "2.0", TextCompare: false) == 0) | (Operators.CompareString(array[1], "2,0", TextCompare: false) == 0))
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF2;
									}
									else
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF3;
									}
									objRevisions.SourceAppName = array[2];
									objRevisions.objECAD.CreationDate = array[3];
									objRevisions.BoardFileVersion = Conversions.ToInteger(array[5]);
								}
								else if (Information.UBound(array) == 3)
								{
									objRevisions.FileType = Strings.UCase(array[0]);
									if ((Operators.CompareString(array[1], "2.0", TextCompare: false) == 0) | (Operators.CompareString(array[1], "2,0", TextCompare: false) == 0))
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF2;
									}
									else
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF3;
									}
									objRevisions.SourceAppName = array[2];
									objRevisions.objECAD.CreationDate = array[3];
									objRevisions.BoardFileVersion = 1;
								}
								else
								{
									objRevisions.FileType = Strings.UCase(array[0]);
									if ((Operators.CompareString(array[1], "2.0", TextCompare: false) == 0) | (Operators.CompareString(array[1], "2,0", TextCompare: false) == 0))
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF2;
									}
									else
									{
										objRevisions.SourceFormat = clsECADRevisions.eSourceFormat.IDF3;
									}
									objRevisions.SourceAppName = clsLanguage.langStr(949);
									objRevisions.objECAD.CreationDate = array[2];
									objRevisions.BoardFileVersion = Conversions.ToInteger(array[3]);
								}
							}
							if (num == 2)
							{
								objRevisions.BoardName = RemoveSuffix(NameOnly(BrdNameIn));
								switch (array[Information.UBound(array)].ToUpper())
								{
								case "THOU":
									objRevisions.Units = clsECADRevisions.IDFUnits.iuTHOU;
									num4 = 0.0254;
									break;
								case "INCH":
								case "INCHES":
									objRevisions.Units = clsECADRevisions.IDFUnits.iuINCH;
									num4 = 25.4;
									break;
								default:
									objRevisions.Units = clsECADRevisions.IDFUnits.iuMM;
									num4 = 1.0;
									break;
								}
							}
							break;
						case ".BOARD_OUTLINE":
						case ".PANEL_OUTLINE":
						{
							int num6 = num;
							if (num6 == 0)
							{
								clsBoard = objRevisions.objECAD.Boards[0];
								clsBoard.AddInstance().OnTop = true;
								clsBoard.Name = objRevisions.BoardName;
								clsBoard.Type = clsBaseComponent.ComponentType.ctBOARD;
								clsBoard.Name = NameOnly(RemoveSuffix(objRevisions.ECADFilePath));
								if (Operators.CompareString(text2, ".BOARD_OUTLINE", TextCompare: false) == 0)
								{
									clsExtrusion = clsBoard.Shape.AddExtrusion();
									clsExtrusion.ExtrudeType = clsExtrusion.enmExtrudeType.etBossExtrude;
									clsExtrusion.Name = clsLanguage.langStr(939);
								}
								else
								{
									clsBoard.IsPanel = true;
									clsExtrusion = clsBoard.Shape.AddExtrusion();
									clsExtrusion.ExtrudeType = clsExtrusion.enmExtrudeType.etBossExtrude;
									clsExtrusion.Name = clsLanguage.langStr(941);
								}
							}
							else if (num6 == 1)
							{
								objRevisions.objECAD.AddLayer();
								objRevisions.objECAD.Layers[0].type = clsLayer.layerType.DIELECTRIC;
								objRevisions.objECAD.Layers[0].name = clsLanguage.langStr(1501) + " 1";
								objRevisions.objECAD.Layers[0].height = StrToDbl(array[0]) * num4;
								clsExtrusion.zMinDef = clsExtrusion.enmZdefinition.zLayerBottom;
								clsExtrusion.zMaxDef = clsExtrusion.enmZdefinition.zLayerTop;
								clsExtrusion.zMinLayer = 0;
								clsExtrusion.zMaxLayer = 0;
								clsExtrusion.Name = "Board_Outline";
							}
							else if (num6 == 2)
							{
								x = StrToDbl(array[1]) * num4;
								y = StrToDbl(array[2]) * num4;
								double num7 = 0.0;
							}
							else
							{
								if (num6 <= 2)
								{
									break;
								}
								int num8 = num3;
								num3 = Conversions.ToInteger(array[0]);
								if (num8 != num3)
								{
									clsExtrusion = clsBoard.Shape.AddExtrusion();
									clsExtrusion.Name = clsLanguage.langStr(940) + " " + Conversions.ToString(num3);
									clsExtrusion.ExtrudeType = clsExtrusion.enmExtrudeType.etThruCut;
									x = StrToDbl(array[1]) * num4;
									y = StrToDbl(array[2]) * num4;
									break;
								}
								clsLineSegment = clsExtrusion.AddLineSegment();
								clsLineSegment.x1 = x;
								clsLineSegment.y1 = y;
								clsLineSegment.x2 = StrToDbl(array[1]) * num4;
								clsLineSegment.y2 = StrToDbl(array[2]) * num4;
								double num7 = StrToDbl(array[3]);
								if (num7 == 0.0)
								{
									clsLineSegment.segType = clsLineSegment.enumsegType.stLine;
								}
								else if (num7 == 360.0)
								{
									clsLineSegment.Diameter = CalcDiameter(clsLineSegment.x1, clsLineSegment.y1, clsLineSegment.x2, clsLineSegment.y2);
									clsLineSegment.segType = clsLineSegment.enumsegType.stCircle;
									clsLineSegment.x2 = 0.0;
									clsLineSegment.y2 = 0.0;
								}
								else
								{
									clsLineSegment.segType = clsLineSegment.enumsegType.stArc;
								}
								clsLineSegment.IncludeAngle = num7;
								x = clsLineSegment.x2;
								y = clsLineSegment.y2;
							}
							break;
						}
						case ".END_BOARD_OUTLINE":
							if (num == 0 && clsExtrusion.nLineSegments < 1)
							{
								AddError(clsImportError.enumCodes.ecNO_BOARDOUTLINE, clsImportError.enumSeverity.eCRITICAL, 0, "");
							}
							break;
						case ".ROUTE_OUTLINE":
						case ".PLACE_KEEPOUT":
						case ".ROUTE_KEEPOUT":
						case ".VIA_KEEPOUT":
						case ".PLACE_REGION":
						case ".OTHER_OUTLINE":
						case ".PLACE_OUTLINE":
						{
							int num9 = num;
							if (num9 == 0)
							{
								switch (text2)
								{
								case ".ROUTE_OUTLINE":
								{
									clsBoard obj10 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctROUTE_KEEPIN;
									clsKeepout = obj10.AddKeepout(ref KeepoutType);
									break;
								}
								case ".PLACE_KEEPOUT":
								{
									clsBoard obj9 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctCOMP_KEEPOUT;
									clsKeepout = obj9.AddKeepout(ref KeepoutType);
									break;
								}
								case ".ROUTE_KEEPOUT":
								{
									clsBoard obj8 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctROUTE_KEEPOUT;
									clsKeepout = obj8.AddKeepout(ref KeepoutType);
									break;
								}
								case ".VIA_KEEPOUT":
								{
									clsBoard obj7 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctVIA_KEEPOUT;
									clsKeepout = obj7.AddKeepout(ref KeepoutType);
									break;
								}
								case ".PLACE_OUTLINE":
								{
									clsBoard obj6 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctCOMP_KEEPIN;
									clsKeepout = obj6.AddKeepout(ref KeepoutType);
									break;
								}
								case ".PLACE_REGION":
								{
									clsBoard obj5 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctCOMP_GROUP;
									clsKeepout = obj5.AddKeepout(ref KeepoutType);
									break;
								}
								default:
								{
									clsBoard obj4 = objRevisions.objECAD.Boards[0];
									clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctOTHER_OUTLINE;
									clsKeepout = obj4.AddKeepout(ref KeepoutType);
									break;
								}
								}
								clsInstance2 = clsKeepout.AddInstance();
								clsExtrusion2 = clsKeepout.Shape.AddExtrusion();
								clsExtrusion2.ExtrudeType = clsExtrusion.enmExtrudeType.etBossExtrude;
								if ((Information.UBound(array) > 0) & (objRevisions.SourceFormat == clsECADRevisions.eSourceFormat.IDF3))
								{
									string left3 = array[1].ToUpper();
									if (Operators.CompareString(left3, "MCAD", TextCompare: false) != 0)
									{
										if (Operators.CompareString(left3, "ECAD", TextCompare: false) == 0)
										{
											clsKeepout.Owner = clsKeepout.KeepoutOwner.oECAD;
										}
										else
										{
											clsKeepout.Owner = clsKeepout.KeepoutOwner.oUNOWNED;
										}
									}
									else
									{
										clsKeepout.Owner = clsKeepout.KeepoutOwner.oMCAD;
									}
								}
								switch (text2)
								{
								case ".ROUTE_OUTLINE":
									clsKeepout.Name = clsLanguage.langStr(509) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nRouteKeepIns);
									clsExtrusion2.Name = clsLanguage.langStr(942);
									clsKeepout.RoutingLayerType = clsKeepout.RoutingLayers.orlALL;
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nRouteKeepIns);
									break;
								case ".PLACE_KEEPOUT":
									clsKeepout.Name = clsLanguage.langStr(512) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompKeepOuts);
									clsExtrusion2.Name = clsLanguage.langStr(943);
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompKeepOuts);
									break;
								case ".ROUTE_KEEPOUT":
									clsKeepout.Name = clsLanguage.langStr(511) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nRouteKeepOuts);
									clsExtrusion2.Name = clsLanguage.langStr(944);
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nRouteKeepOuts);
									break;
								case ".VIA_KEEPOUT":
									clsKeepout.Name = clsLanguage.langStr(513) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nViaKeepOuts);
									clsExtrusion2.Name = clsLanguage.langStr(945);
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nViaKeepOuts);
									break;
								case ".PLACE_OUTLINE":
									clsKeepout.Name = clsLanguage.langStr(510) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompKeepIns);
									clsExtrusion2.Name = clsLanguage.langStr(946);
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompKeepIns);
									break;
								case ".PLACE_REGION":
									clsKeepout.Name = clsLanguage.langStr(1141) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompGroups);
									clsExtrusion2.Name = clsLanguage.langStr(1143);
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompGroups);
									break;
								case ".OTHER_OUTLINE":
									clsExtrusion2.Name = clsLanguage.langStr(947);
									clsInstance2.ID = clsOptions.Instance.GetCADFeatureName(ref clsKeepout.Type) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nOtherOutlines);
									break;
								}
							}
							else if (num9 == 1)
							{
								switch (text2)
								{
								case ".ROUTE_OUTLINE":
								case ".ROUTE_KEEPOUT":
									switch (array[0].ToUpper())
									{
									case "TOP":
										clsKeepout.RoutingLayerType = clsKeepout.RoutingLayers.orlTOP;
										clsInstance2.OnTop = true;
										clsInstance2.ID = clsInstance2.ID + "-" + clsKeepout.RoutingLayersAsString();
										clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerTop;
										clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerTop;
										clsExtrusion2.zMinLayer = 0;
										clsExtrusion2.zMaxLayer = 0;
										flag = false;
										break;
									case "BOTTOM":
										clsKeepout.RoutingLayerType = clsKeepout.RoutingLayers.orlBOTTOM;
										clsInstance2.OnTop = false;
										clsInstance2.ID = clsInstance2.ID + "-" + clsKeepout.RoutingLayersAsString();
										clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerBottom;
										clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerBottom;
										clsExtrusion2.zMinLayer = 0;
										clsExtrusion2.zMaxLayer = 0;
										flag = false;
										break;
									case "BOTH":
										clsKeepout.RoutingLayerType = clsKeepout.RoutingLayers.orlBOTH;
										clsInstance2.OnTop = true;
										clsInstance2.ID = clsInstance2.ID + "-" + clsKeepout.RoutingLayersAsString();
										flag = true;
										break;
									case "INNER":
										clsKeepout.RoutingLayerType = clsKeepout.RoutingLayers.orlINNER;
										clsInstance2.OnTop = true;
										clsInstance2.ID = clsInstance2.ID + "-" + clsKeepout.RoutingLayersAsString();
										flag = true;
										break;
									default:
										clsKeepout.RoutingLayerType = clsKeepout.RoutingLayers.orlALL;
										clsInstance2.OnTop = true;
										clsInstance2.ID = clsInstance2.ID + "-" + clsKeepout.RoutingLayersAsString();
										flag = true;
										break;
									}
									break;
								case ".PLACE_KEEPOUT":
								case ".PLACE_OUTLINE":
								{
									string left5 = array[0].ToUpper();
									if (Operators.CompareString(left5, "BOTTOM", TextCompare: false) != 0)
									{
										if (Operators.CompareString(left5, "TOP", TextCompare: false) == 0)
										{
											flag = false;
											clsInstance2.OnTop = true;
											clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerTop;
											clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerTop;
											clsExtrusion2.zMinLayer = 0;
											clsExtrusion2.zMaxLayer = 0;
											if (Information.UBound(array) > 0)
											{
												clsExtrusion2.zMaxOffset = StrToDbl(array[1]) * num4;
											}
										}
										else
										{
											flag = true;
											clsInstance2.OnTop = true;
											clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerTop;
											clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerTop;
											clsExtrusion2.zMinLayer = 0;
											clsExtrusion2.zMaxLayer = 0;
											if (Information.UBound(array) > 0)
											{
												clsExtrusion2.zMaxOffset = StrToDbl(array[1]) * num4;
											}
										}
									}
									else
									{
										flag = false;
										clsInstance2.OnTop = false;
										clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerBottom;
										clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerBottom;
										clsExtrusion2.zMinLayer = 0;
										clsExtrusion2.zMaxLayer = 0;
										if (Information.UBound(array) > 0)
										{
											clsExtrusion2.zMaxOffset = 0.0 - StrToDbl(array[1]) * num4;
										}
									}
									break;
								}
								case ".PLACE_REGION":
								{
									string left6 = array[0].ToUpper();
									if (Operators.CompareString(left6, "BOTTOM", TextCompare: false) != 0)
									{
										if (Operators.CompareString(left6, "TOP", TextCompare: false) == 0)
										{
											flag = false;
											clsInstance2.OnTop = true;
											clsInstance2.parentComponent.Shape.Extrusions[0].zMax = objRevisions.objECAD.Layers[0].height;
											clsInstance2.parentComponent.Shape.Extrusions[0].zMin = objRevisions.objECAD.Layers[0].height;
										}
										else
										{
											flag = true;
											clsInstance2.OnTop = true;
										}
									}
									else
									{
										flag = false;
										clsInstance2.OnTop = false;
										clsInstance2.parentComponent.Shape.Extrusions[0].zMax = 0.0;
										clsInstance2.parentComponent.Shape.Extrusions[0].zMin = 0.0;
									}
									if (Operators.CompareString(array[1], "", TextCompare: false) == 0)
									{
										clsKeepout.Name = clsLanguage.langStr(1141) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompGroups);
									}
									else
									{
										clsKeepout.Name = array[1];
									}
									break;
								}
								case ".OTHER_OUTLINE":
									if (Operators.CompareString(array[0], "", TextCompare: false) == 0)
									{
										clsKeepout.Name = clsLanguage.langStr(518) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nOtherOutlines);
									}
									else
									{
										clsKeepout.Name = array[0];
									}
									if (Information.UBound(array) > 1)
									{
										clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerBottom;
										clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerBottom;
										clsExtrusion2.zMinLayer = 0;
										clsExtrusion2.zMaxLayer = 0;
										string left4 = array[2].ToUpper();
										if (Operators.CompareString(left4, "BOTTOM", TextCompare: false) == 0)
										{
											clsInstance2.OnTop = false;
											clsExtrusion2.zMaxOffset = 0.0 - StrToDbl(array[1]) * num4;
										}
										else
										{
											clsInstance2.OnTop = true;
											clsExtrusion2.zMaxOffset = StrToDbl(array[1]) * num4;
											clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerTop;
											clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerTop;
										}
									}
									else
									{
										clsInstance2.OnTop = true;
										clsExtrusion2.zMinDef = clsExtrusion.enmZdefinition.zLayerTop;
										clsExtrusion2.zMaxDef = clsExtrusion.enmZdefinition.zLayerTop;
										clsExtrusion2.zMinLayer = 0;
										clsExtrusion2.zMaxLayer = 0;
										clsExtrusion2.zMaxOffset = StrToDbl(array[1]) * num4;
									}
									zMinDef = clsExtrusion2.zMinDef;
									zMaxDef = clsExtrusion2.zMaxDef;
									zMinLayer = clsExtrusion2.zMinLayer;
									zMaxLayer = clsExtrusion2.zMaxLayer;
									onTop = clsInstance2.OnTop;
									zMaxOffset = clsExtrusion2.zMaxOffset;
									break;
								}
							}
							else if (num9 == 2)
							{
								num3 = Conversions.ToInteger(array[0]);
								x = StrToDbl(array[1]) * num4;
								y = StrToDbl(array[2]) * num4;
								double num7 = 0.0;
							}
							else
							{
								if (num9 <= 2)
								{
									break;
								}
								int num10 = num3;
								num3 = Conversions.ToInteger(array[0]);
								if (num10 != num3)
								{
									clsExtrusion2 = clsKeepout.Shape.AddExtrusion();
									clsExtrusion2.Name = clsLanguage.langStr(947) + " " + Conversions.ToString(num3 + 1);
									clsExtrusion2.ExtrudeType = clsExtrusion.enmExtrudeType.etBossExtrude;
									clsExtrusion2.zMinDef = zMinDef;
									clsExtrusion2.zMaxDef = zMaxDef;
									clsExtrusion2.zMinLayer = zMinLayer;
									clsExtrusion2.zMaxLayer = zMaxLayer;
									clsInstance2.OnTop = onTop;
									clsExtrusion2.zMaxOffset = zMaxOffset;
									x = StrToDbl(array[1]) * num4;
									y = StrToDbl(array[2]) * num4;
									break;
								}
								clsLineSegment = clsExtrusion2.AddLineSegment();
								clsLineSegment.x1 = x;
								clsLineSegment.y1 = y;
								clsLineSegment.x2 = StrToDbl(array[1]) * num4;
								clsLineSegment.y2 = StrToDbl(array[2]) * num4;
								double num7 = StrToDbl(array[3]);
								if (num7 == 0.0)
								{
									clsLineSegment.segType = clsLineSegment.enumsegType.stLine;
								}
								else if (num7 == 360.0)
								{
									clsLineSegment.Diameter = CalcDiameter(clsLineSegment.x1, clsLineSegment.y1, clsLineSegment.x2, clsLineSegment.y2);
									clsLineSegment.segType = clsLineSegment.enumsegType.stCircle;
									clsLineSegment.x2 = 0.0;
									clsLineSegment.y2 = 0.0;
								}
								else
								{
									clsLineSegment.segType = clsLineSegment.enumsegType.stArc;
								}
								clsLineSegment.IncludeAngle = num7;
								x = clsLineSegment.x2;
								y = clsLineSegment.y2;
							}
							break;
						}
						case ".END_PLACE_KEEPOUT":
						case ".END_PLACE_OUTLINE":
						case ".END_PLACE_REGION":
						{
							if (!unchecked(num == 0 && flag))
							{
								break;
							}
							clsKeepout clsKeepout2 = null;
							switch (text2)
							{
							case ".END_PLACE_KEEPOUT":
							{
								clsBoard obj3 = objRevisions.objECAD.Boards[0];
								clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctCOMP_KEEPOUT;
								clsKeepout2 = obj3.AddKeepout(ref KeepoutType);
								if (Operators.CompareString(clsKeepout.Name, "", TextCompare: false) == 0)
								{
									clsKeepout2.Name = clsLanguage.langStr(512) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompKeepOuts);
								}
								else
								{
									clsKeepout2.Name = clsKeepout.Name;
								}
								break;
							}
							case ".END_PLACE_OUTLINE":
							{
								clsBoard obj2 = objRevisions.objECAD.Boards[0];
								clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctCOMP_KEEPIN;
								clsKeepout2 = obj2.AddKeepout(ref KeepoutType);
								if (Operators.CompareString(clsKeepout.Name, "", TextCompare: false) == 0)
								{
									clsKeepout2.Name = clsLanguage.langStr(510) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompKeepIns);
								}
								else
								{
									clsKeepout2.Name = clsKeepout.Name;
								}
								break;
							}
							case ".END_PLACE_REGION":
							{
								clsBoard obj = objRevisions.objECAD.Boards[0];
								clsBaseComponent.ComponentType KeepoutType = clsBaseComponent.ComponentType.ctCOMP_GROUP;
								clsKeepout2 = obj.AddKeepout(ref KeepoutType);
								if (Operators.CompareString(clsKeepout.Name, "", TextCompare: false) == 0)
								{
									clsKeepout2.Name = clsLanguage.langStr(1141) + " " + Conversions.ToString(objRevisions.objECAD.Boards[0].nCompGroups);
								}
								else
								{
									clsKeepout2.Name = clsKeepout.Name;
								}
								break;
							}
							}
							clsKeepout2.AddInstance().OnTop = false;
							clsExtrusion clsExtrusion4 = clsKeepout2.Shape.AddExtrusion();
							clsExtrusion4.ExtrudeType = clsExtrusion.enmExtrudeType.etBossExtrude;
							clsExtrusion4.zMinDef = clsExtrusion.enmZdefinition.zLayerBottom;
							clsExtrusion4.zMaxDef = clsExtrusion.enmZdefinition.zLayerBottom;
							clsExtrusion4.zMinLayer = 0;
							clsExtrusion4.zMaxLayer = 0;
							clsExtrusion4.zMaxOffset = 0.0 - clsExtrusion2.zMaxOffset;
							switch (text2)
							{
							case ".END_PLACE_KEEPOUT":
								clsExtrusion4.Name = clsLanguage.langStr(943);
								break;
							case ".END_PLACE_OUTLINE":
								clsExtrusion4.Name = clsLanguage.langStr(946);
								break;
							case ".END_PLACE_REGION":
								clsExtrusion4.Name = clsLanguage.langStr(1143);
								break;
							}
							int num5 = clsExtrusion2.nLineSegments - 1;
							for (int i = 0; i <= num5; i++)
							{
								clsLineSegment clsLineSegment2 = clsExtrusion4.AddLineSegment();
								clsLineSegment2.x1 = clsExtrusion2.LineSegments[i].x1;
								clsLineSegment2.y1 = clsExtrusion2.LineSegments[i].y1;
								clsLineSegment2.x2 = clsExtrusion2.LineSegments[i].x2;
								clsLineSegment2.y2 = clsExtrusion2.LineSegments[i].y2;
								clsLineSegment2.segType = clsExtrusion2.LineSegments[i].segType;
								clsLineSegment2.Diameter = clsExtrusion2.LineSegments[i].Diameter;
								clsLineSegment2.IncludeAngle = clsExtrusion2.LineSegments[i].IncludeAngle;
							}
							clsExtrusion4 = null;
							clsKeepout2 = null;
							flag = false;
							break;
						}
						case ".PLACEMENT":
							if (num <= 0)
							{
								break;
							}
							if (Operators.CompareString(array[0], "#", TextCompare: false) == 0)
							{
								AddError(clsImportError.enumCodes.ecBAD_COMMENT, clsImportError.enumSeverity.eWARNING, num2, "");
								num = 0;
							}
							else if (isOdd(num))
							{
								switch (Information.UBound(array))
								{
								case 0:
									AddError(clsImportError.enumCodes.ecBAD_BOARDLINE, clsImportError.enumSeverity.eCRITICAL, num2, array[0]);
									streamReader.Close();
									goto end_IL_00b8;
								case 1:
								{
									string text3;
									string text4;
									if (!clsOptions.Instance.SwapName)
									{
										text3 = array[0];
										text4 = array[1];
									}
									else
									{
										text4 = array[0];
										text3 = array[1];
									}
									clsComponent = ((!clsOptions.Instance.LinkIDFFilesByNameOnly) ? objRevisions.objECAD.Boards[0].GetComponentByName(text3, text4, MatchBoth: true, ref Found) : objRevisions.objECAD.Boards[0].GetComponentByName(text3, text4, MatchBoth: false, ref Found));
									if (Found)
									{
										clsInstance = clsComponent.AddInstance();
										clsInstance.PartNumber = text4;
										clsInstance.RefDes = "";
										clsInstance.ID = text3 + "_" + text4 + "-" + Conversions.ToString(clsComponent.nInstances);
									}
									else
									{
										AddError(clsImportError.enumCodes.ecMISSING_COMPONENT, clsImportError.enumSeverity.eWARNING, num2, array[1]);
									}
									break;
								}
								default:
								{
									string text3;
									string text4;
									if (!clsOptions.Instance.SwapName)
									{
										text3 = array[0];
										text4 = array[1];
									}
									else
									{
										text4 = array[0];
										text3 = array[1];
									}
									clsComponent = ((!clsOptions.Instance.LinkIDFFilesByNameOnly) ? objRevisions.objECAD.Boards[0].GetComponentByName(text3, text4, MatchBoth: true, ref Found) : objRevisions.objECAD.Boards[0].GetComponentByName(text3, text4, MatchBoth: false, ref Found));
									if (Found)
									{
										clsInstance = clsComponent.AddInstance();
										clsInstance.PartNumber = text4;
										clsInstance.RefDes = array[2];
										clsInstance.ID = text3 + "_" + text4 + "-" + Conversions.ToString(clsComponent.nInstances);
									}
									else
									{
										AddError(clsImportError.enumCodes.ecMISSING_COMPONENT, clsImportError.enumSeverity.eWARNING, num2, array[2]);
									}
									break;
								}
								}
							}
							else
							{
								if (!Found)
								{
									break;
								}
								if (objRevisions.SourceFormat == clsECADRevisions.eSourceFormat.IDF2)
								{
									clsInstance.Xpos = StrToDbl(array[0]) * num4;
									clsInstance.Ypos = StrToDbl(array[1]) * num4;
									clsInstance.Rotation = StrToDbl(array[2]);
									clsInstance.Zpos = 0.0;
									if (Operators.CompareString(array[3], "TOP", TextCompare: false) == 0)
									{
										clsInstance.OnTop = true;
									}
									else
									{
										clsInstance.OnTop = false;
									}
									switch (array[4])
									{
									case "PLACED":
										clsInstance.Placement = clsInstance.InstancePlacement.oPLACED;
										break;
									case "ECAD":
										clsInstance.Owner = clsInstance.InstanceOwner.oECAD;
										break;
									case "MCAD":
										clsInstance.Owner = clsInstance.InstanceOwner.oMCAD;
										break;
									default:
										clsInstance.Placement = clsInstance.InstancePlacement.oUNPLACED;
										break;
									}
									break;
								}
								clsInstance.Xpos = StrToDbl(array[0]) * num4;
								clsInstance.Ypos = StrToDbl(array[1]) * num4;
								double zpos = StrToDbl(array[2]) * num4;
								clsInstance.Rotation = StrToDbl(array[3]);
								if (Operators.CompareString(array[4], "TOP", TextCompare: false) == 0)
								{
									clsInstance.Zpos = zpos;
									clsInstance.OnTop = true;
								}
								else
								{
									clsInstance.Zpos = zpos;
									clsInstance.OnTop = false;
								}
								switch (array[5])
								{
								case "PLACED":
									clsInstance.Placement = clsInstance.InstancePlacement.oPLACED;
									break;
								case "ECAD":
									clsInstance.Owner = clsInstance.InstanceOwner.oECAD;
									break;
								case "MCAD":
									clsInstance.Owner = clsInstance.InstanceOwner.oMCAD;
									break;
								default:
									clsInstance.Placement = clsInstance.InstancePlacement.oUNPLACED;
									break;
								}
							}
							break;
						case ".DRILLED_HOLES":
						{
							if (num == 0)
							{
								break;
							}
							if (Operators.CompareString(array[0], "#", TextCompare: false) == 0)
							{
								AddError(clsImportError.enumCodes.ecBAD_COMMENT, clsImportError.enumSeverity.eWARNING, num2, "");
								break;
							}
							string left = array[3];
							if (Operators.CompareString(left, "PTH", TextCompare: false) != 0)
							{
								if (Operators.CompareString(left, "NPTH", TextCompare: false) == 0)
								{
									clsHole = clsBoard.AddHole(PlatedHole: false);
									if (clsHole.customName != null && clsHole.customName.Contains(clsLanguage.langStr(1571)))
									{
										clsHole.customName = "";
									}
									clsHole.ID = "NPTH_" + Conversions.ToString(clsBoard.nNonPlatedHoles);
								}
							}
							else
							{
								clsHole = clsBoard.AddHole(PlatedHole: true);
								if (clsHole.customName != null && clsHole.customName.Contains(clsLanguage.langStr(1571)))
								{
									clsHole.customName = "";
								}
								clsHole.ID = "PTH_" + Conversions.ToString(clsBoard.nPlatedHoles);
							}
							clsExtrusion clsExtrusion3 = clsHole.Shape.AddExtrusion();
							clsExtrusion3.ExtrudeType = clsExtrusion.enmExtrudeType.etThruCut;
							clsLineSegment = clsExtrusion3.AddLineSegment();
							clsLineSegment.segType = clsLineSegment.enumsegType.stCircle;
							clsLineSegment.Diameter = StrToDbl(array[0]) * num4;
							clsHole.Xpos = StrToDbl(array[1]) * num4;
							clsHole.Ypos = StrToDbl(array[2]) * num4;
							if (Information.UBound(array) > 3)
							{
								clsHole.AssociatedPart = array[4];
							}
							if (Information.UBound(array) > 4)
							{
								switch (array[5])
								{
								case "MTG":
									clsHole.HoleType = clsHole.enmHoleType.htMTG;
									break;
								case "PIN":
									clsHole.HoleType = clsHole.enmHoleType.htPIN;
									break;
								case "TOOL":
									clsHole.HoleType = clsHole.enmHoleType.htTOOL;
									break;
								case "VIA":
									clsHole.HoleType = clsHole.enmHoleType.htVIA;
									break;
								default:
									clsHole.HoleType = clsHole.enmHoleType.htOTHER;
									break;
								}
							}
							else
							{
								clsHole.HoleType = clsHole.enmHoleType.htOTHER;
							}
							if (Information.UBound(array) > 5)
							{
								string left2 = Strings.UCase(array[6]);
								if (Operators.CompareString(left2, "MCAD", TextCompare: false) != 0)
								{
									if (Operators.CompareString(left2, "ECAD", TextCompare: false) == 0)
									{
										clsHole.HoleOwner = clsHole.enmHoleOwner.oMCAD;
									}
									else
									{
										clsHole.HoleOwner = clsHole.enmHoleOwner.oUNOWNED;
									}
								}
								else
								{
									clsHole.HoleOwner = clsHole.enmHoleOwner.oMCAD;
								}
							}
							else
							{
								clsHole.HoleOwner = clsHole.enmHoleOwner.oUNOWNED;
							}
							break;
						}
						case ".NOTES":
							if (num > 0)
							{
								clsNote clsNote = objRevisions.objECAD.Boards[0].AddNote();
								clsNote.Xpos = StrToDbl(array[0]) * num4;
								clsNote.Ypos = StrToDbl(array[1]) * num4;
								clsNote.Height = StrToDbl(array[2]) * num4;
								clsNote.Length = StrToDbl(array[3]) * num4;
								clsNote.Text = array[4];
							}
							break;
						}
						num2++;
						if (text != null)
						{
							continue;
						}
						streamReader.Close();
						goto IL_25e6;
						continue;
						end_IL_00b8:
						break;
					}
				}
				goto end_IL_0047;
				IL_25e6:
				Hashtable hashtable = new Hashtable();
				int num11 = objRevisions.objECAD.Boards[0].nComponents - 1;
				for (int j = 0; j <= num11; j++)
				{
					int num12 = objRevisions.objECAD.Boards[0].Components[j].nInstances - 1;
					for (int k = 0; k <= num12; k++)
					{
						if (Operators.CompareString(objRevisions.objECAD.Boards[0].Components[j].Instances[k].RefDes, "", TextCompare: false) != 0 && !hashtable.ContainsKey(objRevisions.objECAD.Boards[0].Components[j].Instances[k].RefDes))
						{
							hashtable.Add(objRevisions.objECAD.Boards[0].Components[j].Instances[k].RefDes, "CO," + Conversions.ToString(j) + "," + Conversions.ToString(k));
						}
					}
				}
				if (objRevisions.objECAD.Boards[0].nPlatedHoles < 2500)
				{
					int num13 = objRevisions.objECAD.Boards[0].nPlatedHoles - 1;
					for (int l = 0; l <= num13; l++)
					{
						if (!((Operators.CompareString(objRevisions.objECAD.Boards[0].PlatedHoles[l].AssociatedPart, "", TextCompare: false) != 0) & (Operators.CompareString(objRevisions.objECAD.Boards[0].PlatedHoles[l].AssociatedPart, "NOREFDES", TextCompare: false) != 0)))
						{
							continue;
						}
						try
						{
							string text5 = hashtable[objRevisions.objECAD.Boards[0].PlatedHoles[l].AssociatedPart].ToString();
							if (Operators.CompareString(text5, "", TextCompare: false) != 0)
							{
								string[] array2 = text5.Split(',');
								clsInstance clsInstance3 = objRevisions.objECAD.Boards[0].Components[Conversions.ToInteger(array2[1])].Instances[Conversions.ToInteger(array2[2])];
								if (clsInstance3 != null)
								{
									objRevisions.objECAD.Boards[0].PlatedHoles[l].AssociatedInstance = clsInstance3;
									objRevisions.objECAD.Boards[0].PlatedHoles[l].AssociatedPart = clsInstance3.RefDes;
									clsInstance3.AddAssociatedHole(l);
								}
							}
						}
						catch (Exception projectError)
						{
							ProjectData.SetProjectError(projectError);
							ProjectData.ClearProjectError();
						}
					}
				}
				if (objRevisions.objECAD.Boards[0].nNonPlatedHoles < 2500)
				{
					int num14 = objRevisions.objECAD.Boards[0].nNonPlatedHoles - 1;
					for (int m = 0; m <= num14; m++)
					{
						if (!((Operators.CompareString(objRevisions.objECAD.Boards[0].NonPlatedHoles[m].AssociatedPart, "", TextCompare: false) != 0) & (Operators.CompareString(objRevisions.objECAD.Boards[0].NonPlatedHoles[m].AssociatedPart, "NOREFDES", TextCompare: false) != 0)))
						{
							continue;
						}
						try
						{
							string text5 = hashtable[objRevisions.objECAD.Boards[0].NonPlatedHoles[m].AssociatedPart].ToString();
							if (Operators.CompareString(text5, "", TextCompare: false) != 0)
							{
								string[] array2 = text5.Split(',');
								clsInstance clsInstance3 = objRevisions.objECAD.Boards[0].Components[Conversions.ToInteger(array2[1])].Instances[Conversions.ToInteger(array2[2])];
								if (clsInstance3 != null)
								{
									objRevisions.objECAD.Boards[0].NonPlatedHoles[m].AssociatedInstance = clsInstance3;
									objRevisions.objECAD.Boards[0].NonPlatedHoles[m].AssociatedPart = clsInstance3.RefDes;
									clsInstance3.AddAssociatedHole(m);
								}
							}
						}
						catch (Exception projectError2)
						{
							ProjectData.SetProjectError(projectError2);
							ProjectData.ClearProjectError();
						}
					}
				}
				goto IL_29e3;
				IL_29e3:
				if (objRevisions.objECAD.nBoards == 0)
				{
					AddError(clsImportError.enumCodes.ecNO_BOARDOUTLINE, clsImportError.enumSeverity.eCRITICAL, 0, "");
				}
				end_IL_0047:;
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				if (clsBoard == null)
				{
					AddError(clsImportError.enumCodes.ecNO_BOARDOUTLINE, clsImportError.enumSeverity.eCRITICAL, 0, "");
				}
				AddError(clsImportError.enumCodes.ecBAD_BOARDLINE, clsImportError.enumSeverity.eCRITICAL, num2, text);
				objRevisions.objECAD.Boards[0] = null;
				ProjectData.ClearProjectError();
			}
			finally
			{
				clsLineSegment = null;
				clsHole = null;
				clsInstance = null;
				clsComponent = null;
				clsExtrusion2 = null;
				clsInstance2 = null;
				clsKeepout = null;
				clsExtrusion = null;
				clsBoard = null;
				ErrorEncountered = lErrorEncountered;
				ErrorInfo = objErrors;
				result = objRevisions;
			}
			return result;
		}
	}

	private bool GetComponents(ref clsECADRevisions objRevisions, string LibraryFilePath)
	{
		clsComponent CurrentComponent = null;
		clsExtrusion clsExtrusion = null;
		clsLineSegment clsLineSegment = null;
		string[] array = null;
		string text = "";
		double num = 1.0;
		checked
		{
			int num2 = default(int);
			bool flag;
			try
			{
				if (objRevisions.objECAD.nBoards == 0)
				{
					objRevisions.objECAD.AddBoard();
				}
				num2 = 0;
				if (File.Exists(LibraryFilePath))
				{
					StreamReader streamReader = OpenIdfStreamReader(LibraryFilePath, clsOptions.Instance.IDFEncoding);
					using (streamReader)
					{
						string text2;
						byte ReturnCode = default(byte);
						int num3 = default(int);
						double x = default(double);
						double y = default(double);
						do
						{
							text2 = streamReader.ReadLine();
							if (Operators.CompareString(text2, "", TextCompare: false) != 0)
							{
								array = GetRecords(text2, ref ReturnCode);
							}
							else
							{
								array[0] = "";
								text = "";
							}
							switch (array[0].ToUpper())
							{
							case ".ELECTRICAL":
							case ".MECHANICAL":
								text = array[0].ToUpper();
								num3 = 0;
								break;
							case ".END_ELECTRICAL":
							case ".END_MECHANICAL":
								text = array[0].ToUpper();
								num3 = 0;
								break;
							case "PROP":
								text = "PROP";
								num3 = 0;
								break;
							default:
								num3++;
								break;
							}
							switch (text)
							{
							case ".ELECTRICAL":
							case ".MECHANICAL":
							{
								int num4 = num3;
								if (num4 == 1)
								{
									CurrentComponent = new clsComponent();
									if (!clsOptions.Instance.SwapName)
									{
										CurrentComponent.Name = array[0];
										CurrentComponent.PartNumber = array[1];
									}
									else
									{
										CurrentComponent.Name = array[1];
										CurrentComponent.PartNumber = array[0];
									}
									if (Operators.CompareString(text, ".ELECTRICAL", TextCompare: false) == 0)
									{
										CurrentComponent.Type = clsBaseComponent.ComponentType.ctELEC_COMP;
									}
									else
									{
										CurrentComponent.Type = clsBaseComponent.ComponentType.ctMECH_COMP;
									}
									clsExtrusion = CurrentComponent.Shape.AddExtrusion();
									clsExtrusion.zMin = 0.0;
									clsExtrusion.Identifier = clsLanguage.langStr(948);
									if (Information.UBound(array) > 1)
									{
										switch (array[2].ToUpper())
										{
										case "THOU":
											num = 0.0254;
											break;
										case "INCH":
										case "INCHES":
											num = 25.4;
											break;
										default:
											num = 1.0;
											break;
										}
									}
									if (Information.UBound(array) > 2)
									{
										clsExtrusion.zMax = StrToDbl(array[3]) * num;
									}
								}
								else if (num4 == 2)
								{
									x = StrToDbl(array[1]) * num;
									y = StrToDbl(array[2]) * num;
									double num5 = 0.0;
								}
								else if (num4 > 2)
								{
									clsLineSegment = clsExtrusion.AddLineSegment();
									clsLineSegment.x1 = x;
									clsLineSegment.y1 = y;
									clsLineSegment.x2 = StrToDbl(array[1]) * num;
									clsLineSegment.y2 = StrToDbl(array[2]) * num;
									double num5 = StrToDbl(array[3]);
									if (num5 == 0.0)
									{
										clsLineSegment.segType = clsLineSegment.enumsegType.stLine;
									}
									else if (num5 == 360.0)
									{
										clsLineSegment.Diameter = CalcDiameter(clsLineSegment.x1, clsLineSegment.y1, clsLineSegment.x2, clsLineSegment.y2);
										clsLineSegment.segType = clsLineSegment.enumsegType.stCircle;
										clsLineSegment.x2 = 0.0;
										clsLineSegment.y2 = 0.0;
									}
									else
									{
										clsLineSegment.segType = clsLineSegment.enumsegType.stArc;
									}
									clsLineSegment.IncludeAngle = num5;
									x = clsLineSegment.x2;
									y = clsLineSegment.y2;
								}
								break;
							}
							case "PROP":
								if (Information.UBound(array) > 1)
								{
									clsProperty clsProperty = CurrentComponent.AddProperty();
									clsProperty.Name = array[1];
									clsProperty.Value = array[2];
								}
								break;
							case ".END_ELECTRICAL":
							case ".END_MECHANICAL":
								if (CurrentComponent.Shape.Extrusions[0].nLineSegments > 0)
								{
									objRevisions.objECAD.Boards[0].AddExistingComponent(ref CurrentComponent);
								}
								else
								{
									AddError(clsImportError.enumCodes.ecMISSING_COMPONENT_GEO, clsImportError.enumSeverity.eWARNING, num2, "");
								}
								break;
							}
							num2++;
						}
						while (text2 != null);
						streamReader.Close();
					}
				}
				else
				{
					AddError(clsImportError.enumCodes.ecNO_LIBRARYFILE, clsImportError.enumSeverity.eWARNING, 0, "");
				}
			}
			catch (Exception ex)
			{
				ProjectData.SetProjectError(ex);
				Exception ex2 = ex;
				Interaction.MsgBox(ex2.ToString());
				if (Operators.CompareString(LibraryFilePath, "", TextCompare: false) != 0)
				{
					AddError(clsImportError.enumCodes.ecBAD_LIBRARYLINE, clsImportError.enumSeverity.eWARNING, num2 + 1, "");
				}
				flag = false;
				ProjectData.ClearProjectError();
			}
			finally
			{
				clsLineSegment = null;
				clsExtrusion = null;
				CurrentComponent = null;
				flag = true;
			}
			return flag;
		}
	}

	private void AddError(clsImportError.enumCodes ErrorCodeIn, clsImportError.enumSeverity ErrorSeverityIn, int ErrorLineIn, string ErrorStringIn)
	{
		clsImportError clsImportError = new clsImportError();
		ref clsImportError[] reference = ref objErrors;
		checked
		{
			reference = (clsImportError[])Utils.CopyArray(reference, new clsImportError[ErrorCount + 1]);
			objErrors[ErrorCount] = clsImportError;
			clsImportError.ErrorCode = ErrorCodeIn;
			clsImportError.ErrorLine = ErrorLineIn;
			clsImportError.ErrorString = ErrorStringIn;
			clsImportError.ErrorSeverity = ErrorSeverityIn;
			ErrorCount++;
			lErrorEncountered = true;
		}
	}

	private double CalcDiameter(double x1, double y1, double x2, double y2)
	{
		return Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1)) * 2.0;
	}

	private string[] GetRecords(string StringIn, ref byte ReturnCode)
	{
		string[] array = null;
		checked
		{
			string[] result;
			try
			{
				ReturnCode = 0;
				int num = -1;
				bool flag = true;
				bool flag2 = false;
				int num2 = Strings.Len(StringIn);
				for (int i = 1; i <= num2; i++)
				{
					string text = Strings.Mid(StringIn, i, 1);
					if (Operators.CompareString(text, "\"", TextCompare: false) == 0)
					{
						flag2 = !flag2;
					}
					if ((Operators.CompareString(text, " ", TextCompare: false) != 0) & (Operators.CompareString(text, "\t", TextCompare: false) != 0))
					{
						if (flag)
						{
							num++;
							array = (string[])Utils.CopyArray(array, new string[num + 1]);
							array[num] = "";
							flag = false;
						}
						if (Operators.CompareString(text, "\"", TextCompare: false) != 0)
						{
							array[num] += text;
						}
					}
					else if (!flag2)
					{
						flag = true;
					}
					else
					{
						array[num] += text;
					}
				}
				if (array[0].StartsWith("#"))
				{
					ReturnCode = 1;
				}
			}
			catch (Exception projectError)
			{
				ProjectData.SetProjectError(projectError);
				array = (string[])Utils.CopyArray(array, new string[1]);
				array[0] = "";
				ReturnCode = 2;
				ProjectData.ClearProjectError();
			}
			finally
			{
				result = array;
			}
			return result;
		}
	}

	private bool isOdd(int NoIn)
	{
		if (Conversion.Int((double)NoIn / 2.0) != (double)NoIn / 2.0)
		{
			return true;
		}
		return false;
	}

	private double NegNumber(double a)
	{
		if (a == 0.0)
		{
			return 0.0;
		}
		return a - a * 2.0;
	}

	private double StrToDbl(string StringIn)
	{
		double result;
		try
		{
			StringIn = StringIn.ToUpper();
			if (Strings.InStr(StringIn, "MM") > 0)
			{
				StringIn = Strings.Replace(StringIn, "MM", "");
			}
			if (Strings.InStr(StringIn, "THOU") > 0)
			{
				StringIn = Strings.Replace(StringIn, "THOU", "");
			}
			result = ((Operators.CompareString(DecDel, ",", TextCompare: false) != 0) ? Conversions.ToDouble(Strings.Replace(StringIn, ",", DecDel, 1, 1, CompareMethod.Text)) : Conversions.ToDouble(Strings.Replace(StringIn, ".", DecDel, 1, 1, CompareMethod.Text)));
		}
		catch (Exception projectError)
		{
			ProjectData.SetProjectError(projectError);
			result = 0.0;
			ProjectData.ClearProjectError();
		}
		return result;
	}

	private string NameOnly(string InputString)
	{
		string result = "";
		if (Operators.CompareString(InputString, "", TextCompare: false) != 0)
		{
			result = InputString;
			int num = Strings.InStrRev(InputString, "\\");
			if (num != 0)
			{
				result = Strings.Right(InputString, checked(Strings.Len(InputString) - num));
			}
		}
		return result;
	}

	private string RemoveSuffix(string StringIn)
	{
		string result;
		try
		{
			int num = Strings.InStrRev(StringIn, ".");
			result = ((num <= 0) ? StringIn : Strings.Left(StringIn, checked(num - 1)));
		}
		catch (Exception projectError)
		{
			ProjectData.SetProjectError(projectError);
			result = StringIn;
			ProjectData.ClearProjectError();
		}
		return result;
	}

	private static StreamReader OpenIdfStreamReader(string filePath, byte idfEncoding)
	{
		switch (idfEncoding)
		{
		case 1:
			return new StreamReader(filePath, Encoding.GetEncoding(932), detectEncodingFromByteOrderMarks: false, 1);
		case 2:
			return new StreamReader(filePath, Encoding.GetEncoding(1252), detectEncodingFromByteOrderMarks: false, 1);
		case 3:
			return new StreamReader(filePath, Encoding.GetEncoding(1251), detectEncodingFromByteOrderMarks: false);
		case 4:
			return new StreamReader(filePath, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: true);
		case 5:
			return new StreamReader(filePath, Encoding.Unicode, detectEncodingFromByteOrderMarks: true);
		default:
			try
			{
				byte[] array = File.ReadAllBytes(filePath);
				int num = array.Length;
				if (num >= 3 && array[0] == 239 && array[1] == 187 && array[2] == 191)
				{
					return new StreamReader(filePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
				}
				if (num >= 4 && array[0] == byte.MaxValue && array[1] == 254 && array[2] == 0 && array[3] == 0)
				{
					return new StreamReader(filePath, Encoding.UTF32, detectEncodingFromByteOrderMarks: true);
				}
				if (num >= 4 && array[0] == 0 && array[1] == 0 && array[2] == 254 && array[3] == byte.MaxValue)
				{
					return new StreamReader(filePath, new UTF32Encoding(bigEndian: true, byteOrderMark: true), detectEncodingFromByteOrderMarks: true);
				}
				if (num >= 2 && array[0] == byte.MaxValue && array[1] == 254)
				{
					return new StreamReader(filePath, Encoding.Unicode, detectEncodingFromByteOrderMarks: true);
				}
				if (num >= 2 && array[0] == 254 && array[1] == byte.MaxValue)
				{
					return new StreamReader(filePath, Encoding.BigEndianUnicode, detectEncodingFromByteOrderMarks: true);
				}
				if (num >= 4 && num % 2 == 0)
				{
					int num2 = ((num < 4096) ? num : 4096);
					int num3 = 0;
					int num4 = 0;
					for (int i = 0; i < num2; i += 2)
					{
						if (array[i] == 0)
						{
							num3++;
						}
						if (array[i + 1] == 0)
						{
							num4++;
						}
					}
					if (num4 > 0 && num3 == 0)
					{
						return new StreamReader(filePath, Encoding.Unicode, detectEncodingFromByteOrderMarks: false);
					}
					if (num3 > 0 && num4 == 0)
					{
						return new StreamReader(filePath, Encoding.BigEndianUnicode, detectEncodingFromByteOrderMarks: false);
					}
				}
				bool flag = false;
				for (int j = 0; j < num; j++)
				{
					if (array[j] >= 128)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return new StreamReader(filePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
				}
				try
				{
					UTF8Encoding uTF8Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
					uTF8Encoding.GetString(array);
					return new StreamReader(filePath, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: false);
				}
				catch (DecoderFallbackException)
				{
					return new StreamReader(filePath, Encoding.GetEncoding(1251), detectEncodingFromByteOrderMarks: false);
				}
			}
			catch
			{
				return new StreamReader(filePath);
			}
		}
	}
}
