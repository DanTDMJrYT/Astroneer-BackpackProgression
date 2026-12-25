using System.Security.Cryptography;
using System.Text;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.FieldTypes;
using UAssetAPI.Kismet.Bytecode;
using UAssetAPI.Kismet.Bytecode.Expressions;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;

if (args.Length != 6)
{
    Console.Error.WriteLine("Usage: BackpackProgressionBuilder <vanilla_BackpackRail> <out_BackpackRail> <vanilla_AstroCorpse> <out_AstroCorpse> <vanilla_AstroCorpse_Discovery> <out_AstroCorpse_Discovery>");
    return 1;
}

try
{
    BuildBackpackRail(args[0], args[1]);
    BuildAstroCorpse(args[2], args[3]);
    BuildAstroCorpseDiscovery(args[4], args[5]);
    Console.WriteLine("Successfully generated tiered BackpackProgression assets (player + corpse + world discovery backpacks).");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.ToString());
    return 1;
}

static Guid DeterministicGuid(string seed)
{
    byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(seed));
    return new Guid(hash);
}

static void SetVectorProp(NormalExport export, string propName, float x, float y, float z)
{
    StructPropertyData prop = export.Data
        .OfType<StructPropertyData>()
        .FirstOrDefault(p => p.Name.ToString() == propName)
        ?? throw new Exception($"{propName} not found on {export.ObjectName}");

    VectorPropertyData vec = prop.Value.OfType<VectorPropertyData>().FirstOrDefault()
        ?? throw new Exception($"VectorPropertyData not found inside {propName} on {export.ObjectName}");

    vec.Value = new FVector(x, y, z);
}

static void SetRotatorProp(NormalExport export, string propName, float pitch, float yaw, float roll)
{
    StructPropertyData prop = export.Data
        .OfType<StructPropertyData>()
        .FirstOrDefault(p => p.Name.ToString() == propName)
        ?? throw new Exception($"{propName} not found on {export.ObjectName}");

    RotatorPropertyData rot = prop.Value.OfType<RotatorPropertyData>().FirstOrDefault()
        ?? throw new Exception($"RotatorPropertyData not found inside {propName} on {export.ObjectName}");

    rot.Value = new FRotator(pitch, yaw, roll);
}

static void SetOrAddBoolProperty(UAsset asset, NormalExport export, string propName, bool value)
{
    BoolPropertyData? existing = export.Data
        .OfType<BoolPropertyData>()
        .FirstOrDefault(p => p.Name.ToString() == propName);

    if (existing != null)
        existing.Value = value;
    else
        export.Data.Add(new BoolPropertyData(FName.FromString(asset, propName)) { Value = value });
}

static int FindOrAddImport(UAsset asset, string classPackage, string className, int outerIndex, string objectName)
{
    for (int i = 0; i < asset.Imports.Count; i++)
    {
        Import imp = asset.Imports[i];
        if (imp.ObjectName.ToString() == objectName &&
            imp.ClassName.ToString() == className &&
            imp.ClassPackage.ToString() == classPackage &&
            imp.OuterIndex.Index == outerIndex)
        {
            return -(i + 1);
        }
    }

    var newImp = new Import(
        FName.FromString(asset, classPackage),
        FName.FromString(asset, className),
        new FPackageIndex(outerIndex),
        FName.FromString(asset, objectName),
        false
    );
    asset.Imports.Add(newImp);
    return -asset.Imports.Count;
}

static PropertyData DeepCloneProperty(UAsset asset, PropertyData prop)
{
    if (prop is StructPropertyData sp)
    {
        return new StructPropertyData(sp.Name, sp.StructType)
        {
            SerializeNone = sp.SerializeNone,
            StructGUID = sp.StructGUID,
            ArrayIndex = sp.ArrayIndex,
            PropertyGuid = sp.PropertyGuid,
            IsZero = sp.IsZero,
            Value = sp.Value.Select(v => DeepCloneProperty(asset, v)).ToList()
        };
    }
    if (prop is VectorPropertyData vp)
    {
        return new VectorPropertyData(vp.Name)
        {
            ArrayIndex = vp.ArrayIndex,
            PropertyGuid = vp.PropertyGuid,
            IsZero = vp.IsZero,
            Value = new FVector(vp.Value.X, vp.Value.Y, vp.Value.Z)
        };
    }
    if (prop is RotatorPropertyData rp)
    {
        return new RotatorPropertyData(rp.Name)
        {
            ArrayIndex = rp.ArrayIndex,
            PropertyGuid = rp.PropertyGuid,
            IsZero = rp.IsZero,
            Value = new FRotator(rp.Value.Pitch, rp.Value.Yaw, rp.Value.Roll)
        };
    }
    if (prop is GuidPropertyData gp)
    {
        return new GuidPropertyData(gp.Name)
        {
            ArrayIndex = gp.ArrayIndex,
            PropertyGuid = gp.PropertyGuid,
            IsZero = gp.IsZero,
            Value = gp.Value
        };
    }
    if (prop is ObjectPropertyData op)
    {
        return new ObjectPropertyData(op.Name)
        {
            ArrayIndex = op.ArrayIndex,
            PropertyGuid = op.PropertyGuid,
            IsZero = op.IsZero,
            Value = new FPackageIndex(op.Value.Index)
        };
    }
    if (prop is BoolPropertyData bp)
    {
        return new BoolPropertyData(bp.Name)
        {
            ArrayIndex = bp.ArrayIndex,
            PropertyGuid = bp.PropertyGuid,
            IsZero = bp.IsZero,
            Value = bp.Value
        };
    }
    if (prop is EnumPropertyData ep)
    {
        return new EnumPropertyData(ep.Name)
        {
            EnumType = ep.EnumType,
            InnerType = ep.InnerType,
            ArrayIndex = ep.ArrayIndex,
            PropertyGuid = ep.PropertyGuid,
            IsZero = ep.IsZero,
            Value = ep.Value
        };
    }
    if (prop is NamePropertyData np)
    {
        return new NamePropertyData(np.Name)
        {
            ArrayIndex = np.ArrayIndex,
            PropertyGuid = np.PropertyGuid,
            IsZero = np.IsZero,
            Value = np.Value
        };
    }
    if (prop is FloatPropertyData fp)
    {
        return new FloatPropertyData(fp.Name)
        {
            ArrayIndex = fp.ArrayIndex,
            PropertyGuid = fp.PropertyGuid,
            IsZero = fp.IsZero,
            Value = fp.Value
        };
    }
    if (prop is ArrayPropertyData ap)
    {
        return new ArrayPropertyData(ap.Name)
        {
            ArrayType = ap.ArrayType,
            DummyStruct = ap.DummyStruct != null ? (StructPropertyData)DeepCloneProperty(asset, ap.DummyStruct) : null,
            ArrayIndex = ap.ArrayIndex,
            PropertyGuid = ap.PropertyGuid,
            IsZero = ap.IsZero,
            Value = ap.Value.Select(v => DeepCloneProperty(asset, v)).ToArray()
        };
    }
    if (prop is RichCurveKeyPropertyData rk)
    {
        return new RichCurveKeyPropertyData(rk.Name)
        {
            ArrayIndex = rk.ArrayIndex,
            PropertyGuid = rk.PropertyGuid,
            IsZero = rk.IsZero,
            Value = new FRichCurveKey
            {
                InterpMode = rk.Value.InterpMode,
                TangentMode = rk.Value.TangentMode,
                TangentWeightMode = rk.Value.TangentWeightMode,
                Time = rk.Value.Time,
                Value = rk.Value.Value,
                ArriveTangent = rk.Value.ArriveTangent,
                ArriveTangentWeight = rk.Value.ArriveTangentWeight,
                LeaveTangent = rk.Value.LeaveTangent,
                LeaveTangentWeight = rk.Value.LeaveTangentWeight,
            }
        };
    }
    return (PropertyData)prop.Clone();
}

static NormalExport CloneNormalExport(UAsset asset, NormalExport src, string newObjectName)
{
    return new NormalExport(asset, src.Extras != null ? (byte[])src.Extras.Clone() : Array.Empty<byte>())
    {
        ObjectName = FName.FromString(asset, newObjectName),
        OuterIndex = new FPackageIndex(src.OuterIndex.Index),
        ClassIndex = new FPackageIndex(src.ClassIndex.Index),
        SuperIndex = new FPackageIndex(src.SuperIndex.Index),
        TemplateIndex = new FPackageIndex(src.TemplateIndex.Index),
        ObjectFlags = src.ObjectFlags,
        bForcedExport = src.bForcedExport,
        bNotForClient = src.bNotForClient,
        bNotForServer = src.bNotForServer,
        PackageGuid = src.PackageGuid,
        IsInheritedInstance = src.IsInheritedInstance,
        PackageFlags = src.PackageFlags,
        bNotAlwaysLoadedForEditorGame = src.bNotAlwaysLoadedForEditorGame,
        bIsAsset = src.bIsAsset,
        GeneratePublicHash = src.GeneratePublicHash,
        SerializationBeforeSerializationDependencies = src.SerializationBeforeSerializationDependencies.Select(x => new FPackageIndex(x.Index)).ToList(),
        CreateBeforeSerializationDependencies = src.CreateBeforeSerializationDependencies.Select(x => new FPackageIndex(x.Index)).ToList(),
        SerializationBeforeCreateDependencies = src.SerializationBeforeCreateDependencies.Select(x => new FPackageIndex(x.Index)).ToList(),
        CreateBeforeCreateDependencies = src.CreateBeforeCreateDependencies.Select(x => new FPackageIndex(x.Index)).ToList(),
        Data = src.Data.Select(p => DeepCloneProperty(asset, p)).ToList()
    };
}

static NormalExport FindExportByName(UAsset asset, string name)
{
    return asset.Exports.OfType<NormalExport>().FirstOrDefault(e => e.ObjectName.ToString() == name)
        ?? throw new Exception($"NormalExport '{name}' not found");
}

static int FindExportIndex(UAsset asset, Export target)
{
    int idx = asset.Exports.IndexOf(target);
    if (idx < 0) throw new Exception($"Export '{target.ObjectName}' not in Exports list");
    return idx + 1;
}

static NormalExport FindScsNodeForVar(UAsset asset, string internalVarName)
{
    foreach (var e in asset.Exports.OfType<NormalExport>())
    {
        if (!e.ObjectName.ToString().StartsWith("SCS_Node_")) continue;
        var ivn = e.Data.OfType<NamePropertyData>().FirstOrDefault(p => p.Name.ToString() == "InternalVariableName");
        if (ivn != null && ivn.Value.ToString() == internalVarName)
            return e;
    }
    throw new Exception($"SCS_Node for InternalVariableName '{internalVarName}' not found");
}

static void AppendObjectToArrayProp(NormalExport export, string arrayPropName, int exportIndex1Based)
{
    ArrayPropertyData arr = export.Data.OfType<ArrayPropertyData>()
        .FirstOrDefault(p => p.Name.ToString() == arrayPropName)
        ?? throw new Exception($"ArrayPropertyData '{arrayPropName}' not found on {export.ObjectName}");

    var list = arr.Value.ToList();
    list.Add(new ObjectPropertyData(FName.FromString(export.Asset, list.Count.ToString()))
    {
        Value = new FPackageIndex(exportIndex1Based)
    });
    arr.Value = list.ToArray();

    if (!export.CreateBeforeSerializationDependencies.Any(d => d.Index == exportIndex1Based))
        export.CreateBeforeSerializationDependencies.Add(new FPackageIndex(exportIndex1Based));
}

static FObjectProperty CloneObjectProperty(UAsset asset, FObjectProperty src, string newName, int? overridePropertyClass = null)
{
    return new FObjectProperty
    {
        PropertyClass = new FPackageIndex(overridePropertyClass ?? src.PropertyClass.Index),
        ArrayDim = src.ArrayDim,
        ElementSize = src.ElementSize,
        PropertyFlags = src.PropertyFlags,
        RepIndex = src.RepIndex,
        RepNotifyFunc = src.RepNotifyFunc,
        BlueprintReplicationCondition = src.BlueprintReplicationCondition,
        RawValue = src.RawValue,
        SerializedType = src.SerializedType,
        Name = FName.FromString(asset, newName),
        Flags = src.Flags
    };
}

static FStructProperty CloneStructProperty(UAsset asset, FStructProperty src, string newName)
{
    return new FStructProperty
    {
        Struct = new FPackageIndex(src.Struct.Index),
        ArrayDim = src.ArrayDim,
        ElementSize = src.ElementSize,
        PropertyFlags = src.PropertyFlags,
        RepIndex = src.RepIndex,
        RepNotifyFunc = src.RepNotifyFunc,
        BlueprintReplicationCondition = src.BlueprintReplicationCondition,
        RawValue = src.RawValue,
        SerializedType = src.SerializedType,
        Name = FName.FromString(asset, newName),
        Flags = src.Flags
    };
}

static EX_Let CreateMakeRefLet(
    UAsset asset,
    EX_Let templateLet,
    int ucsExportIndex1Based,
    string localVarName,
    string slotName,
    int classExportIndex1Based)
{
    var srcCtx = (EX_Context)templateLet.Expression;
    var srcObjExpr = (EX_InstanceVariable)srcCtx.ObjectExpression;
    var srcFinalFunc = (EX_FinalFunction)srcCtx.ContextExpression;

    KismetPropertyPointer MakeLocalPtr() => new KismetPropertyPointer(new FFieldPath(
        new FName[] { FName.FromString(asset, localVarName) },
        new FPackageIndex(ucsExportIndex1Based)
    ));

    // Support both Slots:MakeReference(FName) (BackpackRail/AstroCorpse) and ChildSlot:MakeReference() (AstroCorpse_Discovery)
    bool isChildSlotMakeRef = (srcFinalFunc.Parameters == null || srcFinalFunc.Parameters.Length == 0);

    KismetPropertyPointer objVarPtr = isChildSlotMakeRef
        ? new KismetPropertyPointer(new FFieldPath(
            new FName[] { FName.FromString(asset, slotName) },
            new FPackageIndex(classExportIndex1Based)))
        : new KismetPropertyPointer(new FFieldPath(
            srcObjExpr.Variable.New.Path.ToArray(),
            new FPackageIndex(srcObjExpr.Variable.New.ResolvedOwner.Index)));

    var finalFunc = new EX_FinalFunction
    {
        StackNode = new FPackageIndex(srcFinalFunc.StackNode.Index),
        Parameters = isChildSlotMakeRef
            ? Array.Empty<KismetExpression>()
            : new KismetExpression[] { new EX_NameConst { Value = FName.FromString(asset, slotName) } }
    };

    var ctx = new EX_Context
    {
        ObjectExpression = new EX_InstanceVariable { Variable = objVarPtr },
        Offset = srcCtx.Offset,
        RValuePointer = MakeLocalPtr(),
        ContextExpression = finalFunc
    };

    return new EX_Let
    {
        Value = MakeLocalPtr(),
        Variable = new EX_LocalVariable { Variable = MakeLocalPtr() },
        Expression = ctx
    };
}

static void AddBackingPanels(
    UAsset asset,
    ClassExport classExport,
    List<FProperty> classPropsList,
    FObjectProperty templateClassProp,
    NormalExport parentScsNode,
    NormalExport scsRoot,
    NormalExport templateScsNode,
    PanelSpec[] panels)
{
    int classExportIdx = FindExportIndex(asset, classExport);
    int scsRootIdx = FindExportIndex(asset, scsRoot);

    int scriptEnginePkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Script/Engine");
    int smcClassIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Class", scriptEnginePkgIdx, "StaticMeshComponent");
    int smcDefaultIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMeshComponent", scriptEnginePkgIdx, "Default__StaticMeshComponent");

    int cubePkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Engine/BasicShapes/Cube");
    int cubeMeshIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMesh", cubePkgIdx, "Cube");

    int shellMatPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Materials/character/suit_fabric_01");
    int shellMatIdx = FindOrAddImport(asset, "/Script/Engine", "MaterialInstanceConstant", shellMatPkgIdx, "suit_fabric_01");
    int bayMatPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Materials/character/suit_fabric_02");
    int bayMatIdx = FindOrAddImport(asset, "/Script/Engine", "MaterialInstanceConstant", bayMatPkgIdx, "suit_fabric_02");

    foreach (PanelSpec p in panels)
    {
        string compExportName = $"{p.PanelName}_GEN_VARIABLE";
        string scsNodeName = $"SCS_Node_{p.PanelName}";
        int matIdx = p.IsDarkBay ? bayMatIdx : shellMatIdx;

        var bodyInstance = new StructPropertyData(FName.FromString(asset, "BodyInstance"), FName.FromString(asset, "BodyInstance"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new BytePropertyData(FName.FromString(asset, "CollisionEnabled"))
                {
                    ByteType = BytePropertyType.FName,
                    EnumType = FName.FromString(asset, "ECollisionEnabled"),
                    EnumValue = FName.FromString(asset, "ECollisionEnabled::NoCollision")
                },
                new NamePropertyData(FName.FromString(asset, "CollisionProfileName"))
                {
                    Value = FName.FromString(asset, "NoCollision")
                }
            }
        };

        var relLoc = new StructPropertyData(FName.FromString(asset, "RelativeLocation"), FName.FromString(asset, "Vector"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new VectorPropertyData(FName.FromString(asset, "RelativeLocation"))
                {
                    Value = new FVector(p.X, p.Y, p.Z)
                }
            }
        };

        var relRot = new StructPropertyData(FName.FromString(asset, "RelativeRotation"), FName.FromString(asset, "Rotator"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new RotatorPropertyData(FName.FromString(asset, "RelativeRotation"))
                {
                    Value = new FRotator(p.Pitch, p.Yaw, p.Roll)
                }
            }
        };

        var relScl = new StructPropertyData(FName.FromString(asset, "RelativeScale3D"), FName.FromString(asset, "Vector"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new VectorPropertyData(FName.FromString(asset, "RelativeScale3D"))
                {
                    Value = new FVector(p.SX, p.SY, p.SZ)
                }
            }
        };

        var dataList = new List<PropertyData>
        {
            new ObjectPropertyData(FName.FromString(asset, "StaticMesh"))
            {
                Value = new FPackageIndex(cubeMeshIdx)
            },
            new ArrayPropertyData(FName.FromString(asset, "OverrideMaterials"))
            {
                ArrayType = FName.FromString(asset, "ObjectProperty"),
                Value = new PropertyData[]
                {
                    new ObjectPropertyData(FName.FromString(asset, "0"))
                    {
                        Value = new FPackageIndex(matIdx)
                    }
                }
            },
            new BoolPropertyData(FName.FromString(asset, "bGenerateOverlapEvents")) { Value = false },
            bodyInstance,
            relLoc,
            relRot,
            relScl,
            new BoolPropertyData(FName.FromString(asset, "bVisible")) { Value = p.StartVisible },
            new BoolPropertyData(FName.FromString(asset, "bHiddenInGame")) { Value = !p.StartVisible }
        };

        // UStaticMeshComponent::Serialize requires 4 zero bytes for empty LODData TArray.
        var smcExport = new NormalExport(asset, new byte[4])
        {
            ObjectName = FName.FromString(asset, compExportName),
            OuterIndex = new FPackageIndex(classExportIdx),
            ClassIndex = new FPackageIndex(smcClassIdx),
            SuperIndex = new FPackageIndex(0),
            TemplateIndex = new FPackageIndex(smcDefaultIdx),
            ObjectFlags = EObjectFlags.RF_Public | EObjectFlags.RF_Transactional | EObjectFlags.RF_ArchetypeObject,
            SerializationBeforeSerializationDependencies = new List<FPackageIndex> { new FPackageIndex(classExportIdx) },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { new FPackageIndex(cubeMeshIdx), new FPackageIndex(matIdx) },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { new FPackageIndex(smcClassIdx), new FPackageIndex(smcDefaultIdx) },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { new FPackageIndex(classExportIdx) },
            Data = dataList
        };

        asset.Exports.Add(smcExport);
        int smcExportIdx = asset.Exports.Count;

        NormalExport panelScs = CloneNormalExport(asset, templateScsNode, scsNodeName);
        panelScs.OuterIndex = new FPackageIndex(scsRootIdx);
        panelScs.Data.OfType<ObjectPropertyData>().First(x => x.Name.ToString() == "ComponentClass").Value = new FPackageIndex(smcClassIdx);
        panelScs.Data.OfType<ObjectPropertyData>().First(x => x.Name.ToString() == "ComponentTemplate").Value = new FPackageIndex(smcExportIdx);
        panelScs.Data.OfType<NamePropertyData>().First(x => x.Name.ToString() == "InternalVariableName").Value = FName.FromString(asset, p.PanelName);

        StructPropertyData guidStruct = panelScs.Data.OfType<StructPropertyData>().First(x => x.Name.ToString() == "VariableGuid");
        guidStruct.Value.OfType<GuidPropertyData>().First().Value = DeterministicGuid($"BackpackProgPanel:{classExport.ObjectName}:{p.PanelName}");

        panelScs.CreateBeforeSerializationDependencies = new List<FPackageIndex>
        {
            new FPackageIndex(smcExportIdx),
            new FPackageIndex(smcClassIdx)
        };

        asset.Exports.Add(panelScs);
        int panelScsIdx = asset.Exports.Count;

        AppendObjectToArrayProp(parentScsNode, "ChildNodes", panelScsIdx);
        AppendObjectToArrayProp(scsRoot, "AllNodes", panelScsIdx);

        // Expose panel as a UProperty on the Blueprint class so UE4SS Lua can toggle it directly by name!
        classPropsList.Add(CloneObjectProperty(asset, templateClassProp, p.PanelName, smcClassIdx));
    }
}

static void AddSocketVisuals(
    UAsset asset,
    ClassExport classExport,
    List<FProperty> classPropsList,
    FObjectProperty templateClassProp,
    NormalExport parentScsNode,
    NormalExport scsRoot,
    NormalExport templateScsNode,
    SlotSpec[] slots)
{
    int classExportIdx = FindExportIndex(asset, classExport);
    int scsRootIdx = FindExportIndex(asset, scsRoot);

    int scriptEnginePkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Script/Engine");
    int smcClassIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Class", scriptEnginePkgIdx, "StaticMeshComponent");
    int smcDefaultIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMeshComponent", scriptEnginePkgIdx, "Default__StaticMeshComponent");

    int smallMeshPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Slots/Content/new/slot_t1b_i");
    int smallMeshIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMesh", smallMeshPkgIdx, "slot_t1b_i");

    int mediumMeshPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Slots/Content/new/slot_t2d");
    int mediumMeshIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMesh", mediumMeshPkgIdx, "slot_t2d");

    int largeMeshPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Slots/Content/new/slot_t3d");
    int largeMeshIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMesh", largeMeshPkgIdx, "slot_t3d");

    int xlMeshPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Models/Sockets/Socket_T4");
    int xlMeshIdx = FindOrAddImport(asset, "/Script/Engine", "StaticMesh", xlMeshPkgIdx, "Socket_T4");

    int smallCounter = 1;
    int medCounter = 1;
    int largeCounter = 1;
    int xlCounter = 1;

    foreach (SlotSpec s in slots)
    {
        bool isSmall = (s.SlotTier == 1);
        bool isXL = (s.SlotTier == 4);
        bool isLarge = (s.SlotTier == 3);
        string sockName = isSmall ? $"BPProgSockS{smallCounter++}" : (isXL ? $"BPProgSockXL{xlCounter++}" : (isLarge ? $"BPProgSockL{largeCounter++}" : $"BPProgSockM{medCounter++}"));
        string compExportName = $"{sockName}_GEN_VARIABLE";
        string scsNodeName = $"SCS_Node_{sockName}";
        int meshIdx = isSmall ? smallMeshIdx : (isXL ? xlMeshIdx : (isLarge ? largeMeshIdx : mediumMeshIdx));

        // Exact Visible Mesh local offset & composed FRotator inside each slot blueprint:
        //   PowerSlotGeneric (Small T1): slot_t1b_i at zero local offset, Rot(-90,0,180)
        //   XLChassisSlot_Extended (0,90,90) + VisibleMesh(-1.1262, 0.1813, -11.5130, Yaw=90) => world (+11.513, -1.126, -0.181)*scale, Rot(-90,0,180)
        //   LargeChassisSlot (0,90,90) + VisibleMesh(Z=-11.284267, Yaw=180) => world X += 11.284267*scale, Rot(0,-90,-90)
        //   PowerResource_ChassisSlot (90,0,0) + VisibleMesh(Z=-1.673567, Yaw=90) => world X += 1.673567*scale, Rot(0,90,90)
        float sx = isSmall ? s.X : (isXL ? (s.X + 11.513008f * s.Scale) : (isLarge ? (s.X + 11.284267f * s.Scale) : (s.X + 1.673567f * s.Scale)));
        float sy = isXL ? (s.Y - 1.126247f * s.Scale) : s.Y;
        float sz = isXL ? (s.Z - 0.181346f * s.Scale) : s.Z;
        float pitch = (isSmall || isXL) ? -90f : 0f;
        float yaw   = isSmall ? (s.Yaw ?? 0f) : (isXL ? 0f : (isLarge ? -90f : 90f));
        float roll  = (isSmall || isXL) ? 180f : (isLarge ? -90f : 90f);

        var bodyInstance = new StructPropertyData(FName.FromString(asset, "BodyInstance"), FName.FromString(asset, "BodyInstance"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new BytePropertyData(FName.FromString(asset, "CollisionEnabled"))
                {
                    ByteType = BytePropertyType.FName,
                    EnumType = FName.FromString(asset, "ECollisionEnabled"),
                    EnumValue = FName.FromString(asset, "ECollisionEnabled::NoCollision")
                },
                new NamePropertyData(FName.FromString(asset, "CollisionProfileName"))
                {
                    Value = FName.FromString(asset, "NoCollision")
                }
            }
        };

        var relLoc = new StructPropertyData(FName.FromString(asset, "RelativeLocation"), FName.FromString(asset, "Vector"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new VectorPropertyData(FName.FromString(asset, "RelativeLocation"))
                {
                    Value = new FVector(sx, sy, sz)
                }
            }
        };

        var relRot = new StructPropertyData(FName.FromString(asset, "RelativeRotation"), FName.FromString(asset, "Rotator"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new RotatorPropertyData(FName.FromString(asset, "RelativeRotation"))
                {
                    Value = new FRotator(pitch, yaw, roll)
                }
            }
        };

        var relScl = new StructPropertyData(FName.FromString(asset, "RelativeScale3D"), FName.FromString(asset, "Vector"))
        {
            SerializeNone = true,
            Value = new List<PropertyData>
            {
                new VectorPropertyData(FName.FromString(asset, "RelativeScale3D"))
                {
                    Value = new FVector(s.Scale, s.Scale, s.Scale)
                }
            }
        };

        // 4 zero bytes for empty LODData TArray on UStaticMeshComponent.
        var smcExport = new NormalExport(asset, new byte[4])
        {
            ObjectName = FName.FromString(asset, compExportName),
            OuterIndex = new FPackageIndex(classExportIdx),
            ClassIndex = new FPackageIndex(smcClassIdx),
            SuperIndex = new FPackageIndex(0),
            TemplateIndex = new FPackageIndex(smcDefaultIdx),
            ObjectFlags = EObjectFlags.RF_Public | EObjectFlags.RF_Transactional | EObjectFlags.RF_ArchetypeObject,
            SerializationBeforeSerializationDependencies = new List<FPackageIndex> { new FPackageIndex(classExportIdx) },
            CreateBeforeSerializationDependencies = new List<FPackageIndex> { new FPackageIndex(meshIdx) },
            SerializationBeforeCreateDependencies = new List<FPackageIndex> { new FPackageIndex(smcClassIdx), new FPackageIndex(smcDefaultIdx) },
            CreateBeforeCreateDependencies = new List<FPackageIndex> { new FPackageIndex(classExportIdx) },
            Data = new List<PropertyData>
            {
                new ObjectPropertyData(FName.FromString(asset, "StaticMesh"))
                {
                    Value = new FPackageIndex(meshIdx)
                },
                new BoolPropertyData(FName.FromString(asset, "CastShadow"))
                {
                    Value = false
                },
                new BoolPropertyData(FName.FromString(asset, "bGenerateOverlapEvents"))
                {
                    Value = false
                },
                bodyInstance,
                relLoc,
                relRot,
                relScl,
                new BoolPropertyData(FName.FromString(asset, "bVisible"))
                {
                    Value = false
                },
                new BoolPropertyData(FName.FromString(asset, "bHiddenInGame"))
                {
                    Value = true
                }
            }
        };

        asset.Exports.Add(smcExport);
        int smcExportIdx = asset.Exports.Count;

        NormalExport sockScs = CloneNormalExport(asset, templateScsNode, scsNodeName);
        sockScs.OuterIndex = new FPackageIndex(scsRootIdx);
        sockScs.Data.OfType<ObjectPropertyData>().First(x => x.Name.ToString() == "ComponentClass").Value = new FPackageIndex(smcClassIdx);
        sockScs.Data.OfType<ObjectPropertyData>().First(x => x.Name.ToString() == "ComponentTemplate").Value = new FPackageIndex(smcExportIdx);
        sockScs.Data.OfType<NamePropertyData>().First(x => x.Name.ToString() == "InternalVariableName").Value = FName.FromString(asset, sockName);

        StructPropertyData guidStruct = sockScs.Data.OfType<StructPropertyData>().First(x => x.Name.ToString() == "VariableGuid");
        guidStruct.Value.OfType<GuidPropertyData>().First().Value = DeterministicGuid($"BackpackProgSock:{classExport.ObjectName}:{sockName}");

        sockScs.CreateBeforeSerializationDependencies = new List<FPackageIndex>
        {
            new FPackageIndex(smcExportIdx),
            new FPackageIndex(smcClassIdx)
        };

        asset.Exports.Add(sockScs);
        int sockScsIdx = asset.Exports.Count;

        AppendObjectToArrayProp(parentScsNode, "ChildNodes", sockScsIdx);
        AppendObjectToArrayProp(scsRoot, "AllNodes", sockScsIdx);

        classPropsList.Add(CloneObjectProperty(asset, templateClassProp, sockName, smcClassIdx));
    }
}

static void ExpandBlueprintSlots(
    UAsset asset,
    string classExportName,
    string itemSlotsContainerVarName,
    string leftTemplateSlotExportName,
    string rightTemplateSlotExportName,
    string templateScsVarName,
    string templateClassPropName,
    string makeArrayVarName,
    string templateMakeRefSlotName,
    int firstReturnValSuffix,
    float smallSlotScale,
    (string ExportName, float X, float Y, float Z)[] existingUpdates,
    SlotSpec[] newSlots,
    PanelSpec[] backingPanels)
{
    foreach (var upd in existingUpdates)
    {
        NormalExport exp = FindExportByName(asset, upd.ExportName);
        SetVectorProp(exp, "RelativeLocation", upd.X, upd.Y, upd.Z);
        SetVectorProp(exp, "RelativeScale3D", smallSlotScale, smallSlotScale, smallSlotScale);
        SetOrAddBoolProperty(asset, exp, "SlotVisible", true);
        SetOrAddBoolProperty(asset, exp, "bVisible", true);
    }

    ClassExport classExport = asset.Exports.OfType<ClassExport>()
        .FirstOrDefault(e => e.ObjectName.ToString() == classExportName)
        ?? throw new Exception($"ClassExport '{classExportName}' not found");

    FunctionExport ucsExport = asset.Exports.OfType<FunctionExport>()
        .FirstOrDefault(e => e.ObjectName.ToString() == "UserConstructionScript")
        ?? throw new Exception("UserConstructionScript FunctionExport not found");
    int ucsIndex = FindExportIndex(asset, ucsExport);

    NormalExport leftTemplateSlot = FindExportByName(asset, leftTemplateSlotExportName);
    NormalExport rightTemplateSlot = FindExportByName(asset, rightTemplateSlotExportName);
    NormalExport templateScsNode = FindScsNodeForVar(asset, templateScsVarName);
    NormalExport itemSlotsScsNode = FindScsNodeForVar(asset, itemSlotsContainerVarName);
    NormalExport scsRoot = asset.Exports.OfType<NormalExport>()
        .FirstOrDefault(e => e.ObjectName.ToString().StartsWith("SimpleConstructionScript"))
        ?? throw new Exception("SimpleConstructionScript export not found");

    int templateSlotIndexInScs = templateScsNode.Data.OfType<ObjectPropertyData>()
        .First(p => p.Name.ToString() == "ComponentTemplate").Value.Index;

    int medSlotPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Slots/ChassisSlots/PowerResource_ChassisSlot");
    int medSlotClassIdx = FindOrAddImport(asset, "/Script/Engine", "BlueprintGeneratedClass", medSlotPkgIdx, "PowerResource_ChassisSlot_C");

    int largeSlotPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Slots/ChassisSlots/LargeChassisSlot");
    int largeSlotClassIdx = FindOrAddImport(asset, "/Script/Engine", "BlueprintGeneratedClass", largeSlotPkgIdx, "LargeChassisSlot_C");

    int xlSlotPkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, "/Game/Slots/ChassisSlots/XLChassisSlot_Extended");
    int xlSlotClassIdx = FindOrAddImport(asset, "/Script/Engine", "BlueprintGeneratedClass", xlSlotPkgIdx, "XLChassisSlot_Extended_C");

    FObjectProperty templateClassProp = classExport.LoadedProperties
        .OfType<FObjectProperty>()
        .FirstOrDefault(p => p.Name.ToString() == templateClassPropName)
        ?? throw new Exception($"FObjectProperty '{templateClassPropName}' not found on {classExportName}");

    int setArrayIdx = -1;
    EX_SetArray? targetSetArray = null;
    EX_Let? templateLet = null;

    for (int i = 0; i < ucsExport.ScriptBytecode.Length; i++)
    {
        var expr = ucsExport.ScriptBytecode[i];
        if (expr is EX_SetArray sa &&
            sa.AssigningProperty is EX_LocalVariable lv &&
            lv.Variable.New.Path.Length > 0 &&
            lv.Variable.New.Path[0].ToString() == makeArrayVarName)
        {
            setArrayIdx = i;
            targetSetArray = sa;
        }
        else if (expr is EX_Let letExpr &&
                 letExpr.Expression is EX_Context ctx &&
                 ctx.ContextExpression is EX_FinalFunction ff)
        {
            bool matchByParam = ff.Parameters != null && ff.Parameters.Length == 1 &&
                                ff.Parameters[0] is EX_NameConst nc &&
                                nc.Value.ToString() == templateMakeRefSlotName;
            bool matchByObj = (ff.Parameters == null || ff.Parameters.Length == 0) &&
                              ctx.ObjectExpression is EX_InstanceVariable iv &&
                              iv.Variable.New.Path.Length > 0 &&
                              iv.Variable.New.Path[0].ToString() == templateMakeRefSlotName;
            if (matchByParam || matchByObj)
                templateLet = letExpr;
        }
    }

    if (setArrayIdx < 0 || targetSetArray == null)
        throw new Exception($"EX_SetArray for '{makeArrayVarName}' not found in UserConstructionScript");
    if (templateLet == null)
        throw new Exception($"Template EX_Let for MakeReference('{templateMakeRefSlotName}') not found");

    string templateRetVarName = templateLet.Value.New.Path[0].ToString();
    FStructProperty templateRetProp = ucsExport.LoadedProperties
        .OfType<FStructProperty>()
        .FirstOrDefault(p => p.Name.ToString() == templateRetVarName)
        ?? throw new Exception($"FStructProperty '{templateRetVarName}' not found on UserConstructionScript");

    var classPropsList = classExport.LoadedProperties.ToList();
    var ucsPropsList = ucsExport.LoadedProperties.ToList();
    var newLetExprs = new List<KismetExpression>();
    var setArrayElems = targetSetArray.Elements.ToList();

    for (int i = 0; i < newSlots.Length; i++)
    {
        SlotSpec spec = newSlots[i];
        NormalExport slotTemplate = spec.IsRight ? rightTemplateSlot : leftTemplateSlot;

        NormalExport newSlot = CloneNormalExport(asset, slotTemplate, spec.ExportName);
        SetVectorProp(newSlot, "RelativeLocation", spec.X, spec.Y, spec.Z);
        SetVectorProp(newSlot, "RelativeScale3D", spec.Scale, spec.Scale, spec.Scale);
        if (spec.Pitch.HasValue && spec.Yaw.HasValue && spec.Roll.HasValue)
            SetRotatorProp(newSlot, "RelativeRotation", spec.Pitch.Value, spec.Yaw.Value, spec.Roll.Value);

        // Upgrade slots start invisible in SlotsComponent so Astroneer doesn't permanently bake their socket meshes;
        // our toggleable BPProgSock* StaticMeshComponents render the exact slot_t1b_i / slot_t3d meshes when unlocked.
        SetOrAddBoolProperty(asset, newSlot, "SlotVisible", false);
        SetOrAddBoolProperty(asset, newSlot, "bVisible", false);

        // Use ESlotConfiguration::Vertical so unlocked slots allow deployable power generators (solar/wind)
        // to unfold and generate energy instead of folding like CameraFacingLeft/Right backpack slots.
        EnumPropertyData? cfgProp = newSlot.Data.OfType<EnumPropertyData>()
            .FirstOrDefault(p => p.Name.ToString() == "Configuration");
        if (cfgProp != null)
        {
            cfgProp.Value = FName.FromString(asset, "ESlotConfiguration::Vertical");
        }
        else
        {
            newSlot.Data.Add(new EnumPropertyData(FName.FromString(asset, "Configuration"))
            {
                EnumType = FName.FromString(asset, "ESlotConfiguration"),
                Value = FName.FromString(asset, "ESlotConfiguration::Vertical")
            });
        }

        if (spec.SlotTier == 2 || spec.SlotTier == 3 || spec.SlotTier == 4)
        {
            int targetClassIdx = spec.SlotTier == 4 ? xlSlotClassIdx : (spec.SlotTier == 3 ? largeSlotClassIdx : medSlotClassIdx);
            ObjectPropertyData childSlotClassProp = newSlot.Data.OfType<ObjectPropertyData>()
                .First(p => p.Name.ToString() == "ChildSlotClass");
            int oldClassIdx = childSlotClassProp.Value.Index;
            childSlotClassProp.Value = new FPackageIndex(targetClassIdx);

            newSlot.CreateBeforeSerializationDependencies.RemoveAll(d => d.Index == oldClassIdx);
            if (!newSlot.CreateBeforeSerializationDependencies.Any(d => d.Index == targetClassIdx))
                newSlot.CreateBeforeSerializationDependencies.Add(new FPackageIndex(targetClassIdx));
        }

        asset.Exports.Add(newSlot);
        int newSlotExportIdx = asset.Exports.Count;

        NormalExport newScs = CloneNormalExport(asset, templateScsNode, spec.ScsNodeName);
        newScs.Data.OfType<ObjectPropertyData>().First(p => p.Name.ToString() == "ComponentTemplate").Value = new FPackageIndex(newSlotExportIdx);
        newScs.Data.OfType<NamePropertyData>().First(p => p.Name.ToString() == "InternalVariableName").Value = FName.FromString(asset, spec.VarName);

        StructPropertyData guidStruct = newScs.Data.OfType<StructPropertyData>().First(p => p.Name.ToString() == "VariableGuid");
        guidStruct.Value.OfType<GuidPropertyData>().First().Value = DeterministicGuid($"BackpackProg:{classExportName}:{spec.VarName}");

        for (int d = 0; d < newScs.CreateBeforeSerializationDependencies.Count; d++)
        {
            if (newScs.CreateBeforeSerializationDependencies[d].Index == templateSlotIndexInScs)
                newScs.CreateBeforeSerializationDependencies[d] = new FPackageIndex(newSlotExportIdx);
        }

        asset.Exports.Add(newScs);
        int newScsExportIdx = asset.Exports.Count;

        AppendObjectToArrayProp(itemSlotsScsNode, "ChildNodes", newScsExportIdx);
        AppendObjectToArrayProp(scsRoot, "AllNodes", newScsExportIdx);

        classPropsList.Add(CloneObjectProperty(asset, templateClassProp, spec.VarName));

        string retVarName = $"CallFunc_MakeReference_ReturnValue_{firstReturnValSuffix + i}";
        ucsPropsList.Add(CloneStructProperty(asset, templateRetProp, retVarName));

        int classIdxForLet = FindExportIndex(asset, classExport);
        newLetExprs.Add(CreateMakeRefLet(asset, templateLet, ucsIndex, retVarName, spec.VarName, classIdxForLet));
        setArrayElems.Add(new EX_LocalVariable
        {
            Variable = new KismetPropertyPointer(new FFieldPath(
                new FName[] { FName.FromString(asset, retVarName) },
                new FPackageIndex(ucsIndex)
            ))
        });
    }

    AddBackingPanels(
        asset: asset,
        classExport: classExport,
        classPropsList: classPropsList,
        templateClassProp: templateClassProp,
        parentScsNode: itemSlotsScsNode,
        scsRoot: scsRoot,
        templateScsNode: templateScsNode,
        panels: backingPanels
    );

    AddSocketVisuals(
        asset: asset,
        classExport: classExport,
        classPropsList: classPropsList,
        templateClassProp: templateClassProp,
        parentScsNode: itemSlotsScsNode,
        scsRoot: scsRoot,
        templateScsNode: templateScsNode,
        slots: newSlots
    );

    classExport.LoadedProperties = classPropsList.ToArray();
    ucsExport.LoadedProperties = ucsPropsList.ToArray();
    targetSetArray.Elements = setArrayElems.ToArray();

    var bytecodeList = ucsExport.ScriptBytecode.ToList();
    bytecodeList.InsertRange(setArrayIdx, newLetExprs);
    ucsExport.ScriptBytecode = bytecodeList.ToArray();
}

static (float X, float Y) RotateAroundZ(float x, float y, float pivotX, float pivotY, float yawDeg)
{
    double a = yawDeg * Math.PI / 180.0;
    double cos = Math.Cos(a);
    double sin = Math.Sin(a);
    double lx = x - pivotX;
    double ly = y - pivotY;
    return ((float)(pivotX + lx * cos - ly * sin), (float)(pivotY + lx * sin + ly * cos));
}

static void AddTier5SideSmallSlots(List<SlotSpec> list, string namePrefix, float x, float xlTopZ, float scale)
{
    const float pivotY = 113.0f;
    const float podCenterY = 166.0f;
    const float stepY = 31.0f;
    const float stepZ = 32.0f;
    const float curveDeg = 22.0f;
    int idx = 1;
    // Left 3x3 pod (indices 1..9), curved inward toward -X (yaw = -22 deg around inner edge)
    for (int row = 0; row < 3; row++)
    {
        float z = xlTopZ + (1 - row) * stepZ;
        for (int col = 0; col < 3; col++)
        {
            float baseY = -podCenterY + (col - 1) * stepY;
            var (rx, ry) = RotateAroundZ(x, baseY, x, -pivotY, -curveDeg);
            string name = $"{namePrefix}{idx}";
            list.Add(new(name, $"{name}_GEN_VARIABLE", $"SCS_Node_BPProg_Small{idx}", false, 1, rx, ry, z, scale, -90f, -curveDeg, 180f));
            idx++;
        }
    }
    // Right 3x3 pod (indices 10..18), curved inward toward -X (yaw = +22 deg around inner edge)
    for (int row = 0; row < 3; row++)
    {
        float z = xlTopZ + (1 - row) * stepZ;
        for (int col = 0; col < 3; col++)
        {
            float baseY = +podCenterY + (col - 1) * stepY;
            var (rx, ry) = RotateAroundZ(x, baseY, x, +pivotY, +curveDeg);
            string name = $"{namePrefix}{idx}";
            list.Add(new(name, $"{name}_GEN_VARIABLE", $"SCS_Node_BPProg_Small{idx}", true, 1, rx, ry, z, scale, -90f, +curveDeg, 180f));
            idx++;
        }
    }
}

static PanelSpec[] MakeTier5SidePanels(float slotX, float shellX, float bayX, float xlTopZ)
{
    const float pivotY = 113.0f;
    const float podCenterY = 166.0f;
    const float curveDeg = 22.0f;
    var (lsx, lsy) = RotateAroundZ(shellX, -podCenterY, slotX, -pivotY, -curveDeg);
    var (lbx, lby) = RotateAroundZ(bayX,   -podCenterY, slotX, -pivotY, -curveDeg);
    var (rsx, rsy) = RotateAroundZ(shellX, +podCenterY, slotX, +pivotY, +curveDeg);
    var (rbx, rby) = RotateAroundZ(bayX,   +podCenterY, slotX, +pivotY, +curveDeg);
    return new PanelSpec[]
    {
        new("BPProgPanelT5LShell", lsx, lsy, xlTopZ, 0f, -curveDeg, 0f, 0.096f, 1.060f, 0.960f, false, false),
        new("BPProgPanelT5LBay",   lbx, lby, xlTopZ, 0f, -curveDeg, 0f, 0.010f, 1.000f, 0.900f, true,  false),
        new("BPProgPanelT5RShell", rsx, rsy, xlTopZ, 0f, +curveDeg, 0f, 0.096f, 1.060f, 0.960f, false, false),
        new("BPProgPanelT5RBay",   rbx, rby, xlTopZ, 0f, +curveDeg, 0f, 0.010f, 1.000f, 0.900f, true,  false),
    };
}

static void BuildBackpackRail(string inPath, string outPath)
{
    UAsset asset = new UAsset(inPath, EngineVersion.VER_UE4_27);

    // v3.1.0 Clean 5-Tier Progression (100% vanilla scale = 0.25, XL slot centered ABOVE all other slots):
    //   Tier 0 (Start): 8 Small (vanilla Item Slot 1..8 untouched)
    //   Tier 1:         8 Small + 3 Medium (Left Inner Wing: Y = -76.0)
    //   Tier 2:         8 Small + 6 Medium (Right Inner Wing: Y = +76.0)
    //   Tier 3:         8 Small + 6 Medium + 1 Large (Left Outer Wing: Y = -142.0)
    //   Tier 4:         8 Small + 6 Medium + 2 Large (Right Outer Wing: Y = +142.0)
    //   Tier 5:         8 Small + 6 Medium + 2 Large + 1 XL (Top Deck above all slots: Y = 0, Z = 158.0)
    const float X = -47.45855f;
    const float MedWingY   = 76.0f;
    const float LargeWingY = 142.0f;
    const float SlotScale  = 0.25f;
    const float CenterZ    = 48.80677f;
    const float MedStepZ   = 40.0f;
    const float XLTopZ     = 218.0f;

    var existingUpdates = Array.Empty<(string, float, float, float)>();

    var newSlotsList = new List<SlotSpec>
    {
        // Tier 1: Left Inner Wing (3 Medium)
        new("Medium Slot 1", "Medium Slot 1_GEN_VARIABLE", "SCS_Node_BPProg_Med1",   false, 2, X, -MedWingY,   CenterZ + MedStepZ, SlotScale, 90f, 0f, 0f),
        new("Medium Slot 2", "Medium Slot 2_GEN_VARIABLE", "SCS_Node_BPProg_Med2",   false, 2, X, -MedWingY,   CenterZ,            SlotScale, 90f, 0f, 0f),
        new("Medium Slot 3", "Medium Slot 3_GEN_VARIABLE", "SCS_Node_BPProg_Med3",   false, 2, X, -MedWingY,   CenterZ - MedStepZ, SlotScale, 90f, 0f, 0f),
        // Tier 2: Right Inner Wing (3 Medium)
        new("Medium Slot 4", "Medium Slot 4_GEN_VARIABLE", "SCS_Node_BPProg_Med4",   true,  2, X, +MedWingY,   CenterZ + MedStepZ, SlotScale, 90f, 0f, 0f),
        new("Medium Slot 5", "Medium Slot 5_GEN_VARIABLE", "SCS_Node_BPProg_Med5",   true,  2, X, +MedWingY,   CenterZ,            SlotScale, 90f, 0f, 0f),
        new("Medium Slot 6", "Medium Slot 6_GEN_VARIABLE", "SCS_Node_BPProg_Med6",   true,  2, X, +MedWingY,   CenterZ - MedStepZ, SlotScale, 90f, 0f, 0f),
        // Tier 3 & Tier 4: Outer Wings (2 Large)
        new("Large Slot 1",  "Large Slot 1_GEN_VARIABLE",  "SCS_Node_BPProg_Large1", false, 3, X, -LargeWingY, CenterZ,            SlotScale, 0f, 90f, 90f),
        new("Large Slot 2",  "Large Slot 2_GEN_VARIABLE",  "SCS_Node_BPProg_Large2", true,  3, X, +LargeWingY, CenterZ,            SlotScale, 0f, 90f, 90f),
        // Tier 5: Top Deck above all other slots (1 Extra Large) + flanking 3x3 Small pods (18 Small)
        new("XL Slot 1",     "XL Slot 1_GEN_VARIABLE",     "SCS_Node_BPProg_XL1",    false, 4, X, 0f,          XLTopZ,             SlotScale, 0f, 90f, 90f),
    };
    AddTier5SideSmallSlots(newSlotsList, "Small Slot ", X, XLTopZ, SlotScale);

    // Clean two-tone wing panels: white EXO outer shell + dark black recessed bay cleanly behind Medium, Large, and XL sockets.
    //   Medium slot_t2d back = -47.04 => MedBayX = -46.3 (front face -46.80, 0.24 behind slot_t2d)
    //   Large  slot_t3d back = -44.64 => LrgBayX = -43.9 (front face -44.40, 0.24 behind slot_t3d)
    //   XL    Socket_T4 back = -42.63 => XLBayX  = -41.9 (front face -42.40, 0.23 behind Socket_T4)
    const float MedShellX = -41.2f;
    const float MedBayX   = -46.3f;
    const float LrgShellX = -39.0f;
    const float LrgBayX   = -43.9f;
    const float XLShellX  = -37.0f;
    const float XLBayX    = -41.9f;
    var backingPanels = new PanelSpec[]
    {
        new("BPProgPanelT1Shell", MedShellX, -MedWingY,   CenterZ, 0f, 0f, 0f, 0.100f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT1Bay",   MedBayX,   -MedWingY,   CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT2Shell", MedShellX, +MedWingY,   CenterZ, 0f, 0f, 0f, 0.100f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT2Bay",   MedBayX,   +MedWingY,   CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT3Shell", LrgShellX, -LargeWingY, CenterZ, 0f, 0f, 0f, 0.096f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT3Bay",   LrgBayX,   -LargeWingY, CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT4Shell", LrgShellX, +LargeWingY, CenterZ, 0f, 0f, 0f, 0.096f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT4Bay",   LrgBayX,   +LargeWingY, CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT5Shell", XLShellX,  0f,          XLTopZ,  0f, 0f, 0f, 0.096f, 2.020f, 0.960f, false, false),
        new("BPProgPanelT5Bay",   XLBayX,    0f,          XLTopZ,  0f, 0f, 0f, 0.010f, 1.960f, 0.900f, true,  false),
    }.Concat(MakeTier5SidePanels(X, MedShellX, MedBayX, XLTopZ)).ToArray();

    ExpandBlueprintSlots(
        asset: asset,
        classExportName: "BackpackRail_C",
        itemSlotsContainerVarName: "Item Slots",
        leftTemplateSlotExportName: "Item Slot 1_GEN_VARIABLE",
        rightTemplateSlotExportName: "Item Slot 2_GEN_VARIABLE",
        templateScsVarName: "Item Slot 1",
        templateClassPropName: "Item Slot 1",
        makeArrayVarName: "K2Node_MakeArray_Array_3",
        templateMakeRefSlotName: "Item Slot 1",
        firstReturnValSuffix: 17,
        smallSlotScale: SlotScale,
        existingUpdates: existingUpdates,
        newSlots: newSlotsList.ToArray(),
        backingPanels: backingPanels
    );

    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (Exports: {asset.Exports.Count})");
}

static void BuildAstroCorpse(string inPath, string outPath)
{
    UAsset asset = new UAsset(inPath, EngineVersion.VER_UE4_27);

    const float X = -78.09654f;
    const float MedWingY   = 76.0f;
    const float LargeWingY = 142.0f;
    const float SlotScale  = 0.25f;
    const float CenterZ    = 25.78578f;
    const float MedStepZ   = 40.0f;
    const float XLTopZ     = 194.97901f;

    var existingUpdates = Array.Empty<(string, float, float, float)>();

    var newSlotsList = new List<SlotSpec>
    {
        new("MediumSlot1", "MediumSlot1_GEN_VARIABLE", "SCS_Node_BPProg_Med1",   false, 2, X, -MedWingY,   CenterZ + MedStepZ, SlotScale, 90f, 0f, 0f),
        new("MediumSlot2", "MediumSlot2_GEN_VARIABLE", "SCS_Node_BPProg_Med2",   false, 2, X, -MedWingY,   CenterZ,            SlotScale, 90f, 0f, 0f),
        new("MediumSlot3", "MediumSlot3_GEN_VARIABLE", "SCS_Node_BPProg_Med3",   false, 2, X, -MedWingY,   CenterZ - MedStepZ, SlotScale, 90f, 0f, 0f),
        new("MediumSlot4", "MediumSlot4_GEN_VARIABLE", "SCS_Node_BPProg_Med4",   true,  2, X, +MedWingY,   CenterZ + MedStepZ, SlotScale, 90f, 0f, 0f),
        new("MediumSlot5", "MediumSlot5_GEN_VARIABLE", "SCS_Node_BPProg_Med5",   true,  2, X, +MedWingY,   CenterZ,            SlotScale, 90f, 0f, 0f),
        new("MediumSlot6", "MediumSlot6_GEN_VARIABLE", "SCS_Node_BPProg_Med6",   true,  2, X, +MedWingY,   CenterZ - MedStepZ, SlotScale, 90f, 0f, 0f),
        new("LargeSlot1",  "LargeSlot1_GEN_VARIABLE",  "SCS_Node_BPProg_Large1", false, 3, X, -LargeWingY, CenterZ,            SlotScale, 0f, 90f, 90f),
        new("LargeSlot2",  "LargeSlot2_GEN_VARIABLE",  "SCS_Node_BPProg_Large2", true,  3, X, +LargeWingY, CenterZ,            SlotScale, 0f, 90f, 90f),
        new("XLSlot1",     "XLSlot1_GEN_VARIABLE",     "SCS_Node_BPProg_XL1",    false, 4, X, 0f,          XLTopZ,             SlotScale, 0f, 90f, 90f),
    };
    AddTier5SideSmallSlots(newSlotsList, "SmallSlot", X, XLTopZ, SlotScale);

    const float MedShellX = -71.8f;
    const float MedBayX   = -76.9f;
    const float LrgShellX = -69.6f;
    const float LrgBayX   = -74.5f;
    const float XLShellX  = -67.6f;
    const float XLBayX    = -72.5f;
    var backingPanels = new PanelSpec[]
    {
        new("BPProgPanelT1Shell", MedShellX, -MedWingY,   CenterZ, 0f, 0f, 0f, 0.100f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT1Bay",   MedBayX,   -MedWingY,   CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT2Shell", MedShellX, +MedWingY,   CenterZ, 0f, 0f, 0f, 0.100f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT2Bay",   MedBayX,   +MedWingY,   CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT3Shell", LrgShellX, -LargeWingY, CenterZ, 0f, 0f, 0f, 0.096f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT3Bay",   LrgBayX,   -LargeWingY, CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT4Shell", LrgShellX, +LargeWingY, CenterZ, 0f, 0f, 0f, 0.096f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT4Bay",   LrgBayX,   +LargeWingY, CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT5Shell", XLShellX,  0f,          XLTopZ,  0f, 0f, 0f, 0.096f, 2.020f, 0.960f, false, false),
        new("BPProgPanelT5Bay",   XLBayX,    0f,          XLTopZ,  0f, 0f, 0f, 0.010f, 1.960f, 0.900f, true,  false),
    }.Concat(MakeTier5SidePanels(X, MedShellX, MedBayX, XLTopZ)).ToArray();

    ExpandBlueprintSlots(
        asset: asset,
        classExportName: "AstroCorpse_C",
        itemSlotsContainerVarName: "ItemSlots",
        leftTemplateSlotExportName: "ChildSlot_GEN_VARIABLE",
        rightTemplateSlotExportName: "ChildSlot1_GEN_VARIABLE",
        templateScsVarName: "ChildSlot",
        templateClassPropName: "ChildSlot",
        makeArrayVarName: "K2Node_MakeArray_Array_2",
        templateMakeRefSlotName: "ChildSlot",
        firstReturnValSuffix: 14,
        smallSlotScale: SlotScale,
        existingUpdates: existingUpdates,
        newSlots: newSlotsList.ToArray(),
        backingPanels: backingPanels
    );

    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (Exports: {asset.Exports.Count})");
}

static void PopulateDiscoveryLootTables(UAsset asset)
{
    NormalExport harvestable = FindExportByName(asset, "ActorHarvestable_GEN_VARIABLE");

    ArrayPropertyData primaryArr = harvestable.Data.OfType<ArrayPropertyData>()
        .First(p => p.Name.ToString() == "PrimaryItemSpawners");
    ArrayPropertyData secondaryArr = harvestable.Data.OfType<ArrayPropertyData>()
        .First(p => p.Name.ToString() == "SecondaryItemSpawners");

    // Clone structure from an existing FHarvestableItemSpawnerDefinition & FItemProbabilityPair template
    StructPropertyData spawnerTemplate = (StructPropertyData)primaryArr.Value[0];
    StructPropertyData spawnedItemTypesTemplate = spawnerTemplate.Value.OfType<StructPropertyData>()
        .First(p => p.Name.ToString() == "SpawnedItemTypes");
    ArrayPropertyData pairsTemplate = spawnedItemTypesTemplate.Value.OfType<ArrayPropertyData>()
        .First(p => p.Name.ToString() == "ItemProbabilityPairs");
    StructPropertyData pairTemplate = (StructPropertyData)pairsTemplate.Value[0];

    int ImportItemType(string pkgPath)
    {
        string baseName = pkgPath.Split('/')[^1];
        string clsName = baseName + "_C";
        int pkgIdx = FindOrAddImport(asset, "/Script/CoreUObject", "Package", 0, pkgPath);
        int clsIdx = FindOrAddImport(asset, "/Script/Engine", "BlueprintGeneratedClass", pkgIdx, clsName);
        if (!harvestable.CreateBeforeSerializationDependencies.Any(d => d.Index == clsIdx))
            harvestable.CreateBeforeSerializationDependencies.Add(new FPackageIndex(clsIdx));
        return clsIdx;
    }

    var smallItems = new (string Path, float Weight)[]
    {
        ("/Game/Items/ItemTypes/Components/RTG_T1_IT", 0.30f),
        ("/Game/Items/ItemTypes/Components/Battery", 0.70f),
        ("/Game/Items/ItemTypes/Components/Solar_Small", 0.75f),
        ("/Game/Items/ItemTypes/Components/Wind_Small_", 0.75f),
        ("/Game/Items/ItemTypes/Components/Generator_Small", 0.75f),
        ("/Game/Items/ItemTypes/Components/SmelterSmall", 0.35f),
        ("/Game/Items/ItemTypes/Components/Oxygenator_T1", 0.30f),
        ("/Game/Items/ItemTypes/Components/BreadboardPrinter_T1", 0.50f),
        ("/Game/Items/ItemTypes/Components/HydrazineJetpack_IT", 0.35f),
        ("/Game/Items/ItemTypes/Components/ConsumableJumpjet_IT", 0.60f),
        ("/Game/Vehicles/Hoverboard_IT", 0.25f),
        ("/Game/Items/ItemTypes/Components/Oxygen_Tank_Small", 0.70f),
        ("/Game/Items/ItemTypes/Components/Filter", 0.80f),
        ("/Game/Items/ItemTypes/Components/Power_Cells", 0.80f),
        ("/Game/Items/ItemTypes/Components/TetherBundle", 0.90f),
        ("/Game/Items/ItemTypes/Components/ExtenderBundle", 0.65f),
        ("/Game/Items/ItemTypes/Components/Beacon", 0.75f),
        ("/Game/Items/ItemTypes/WorkLight", 0.70f),
        ("/Game/Items/ItemTypes/FloodLight_IT", 0.55f),
        ("/Game/Items/ItemTypes/Components/Dynamite", 0.60f),
        ("/Game/Items/ItemTypes/Components/Repackager_T1", 0.75f),
        ("/Game/Items/ItemTypes/Minables/LiquidCanister", 0.70f),
        ("/Game/Items/ItemTypes/Components/TerrainAnalyzer", 0.50f),
        ("/Game/Items/ItemTypes/Components/Augment_BroadBrush", 0.45f),
        ("/Game/Items/ItemTypes/Components/Augment_FixedAlignment", 0.45f),
        ("/Game/Items/ItemTypes/Components/Augment_Inhibitor", 0.45f),
        ("/Game/Items/ItemTypes/Components/Augment_PerformanceBoost", 0.45f),
        ("/Game/Items/ItemTypes/Components/Augment_PrecisionBrush", 0.45f),
        ("/Game/Items/ItemTypes/Components/Augment_HardTerrain_1", 0.55f),
        ("/Game/Items/ItemTypes/Components/Augment_HardTerrain_2", 0.40f),
        ("/Game/Items/ItemTypes/Components/Augment_HardTerrain_3", 0.30f),
        ("/Game/Items/ItemTypes/Components/ItemType_Glowstick_Bundle", 0.65f),
        ("/Game/Items/ItemTypes/Components/ItemType_Scanner_Probe", 0.40f),
        ("/Game/Items/ItemTypes/Components/ResourceTapper", 0.45f),
        ("/Game/Items/ItemTypes/Fireworks", 0.45f),
        ("/Game/Items/ItemTypes/Components/Horn_T1-02_IT", 0.35f),
        ("/Game/Items/ItemTypes/Collectibles/EXO_Chip_IT", 0.35f),
        ("/Game/Items/ItemTypes/Minables/Graphite", 0.30f),
        ("/Game/Items/ItemTypes/Minables/Quartz", 0.30f),
        ("/Game/Items/ItemTypes/Minables/Scrap", 0.35f),
        ("/Game/Items/ItemTypes/Minables/Astronium", 0.20f),
        ("/Game/Items/ItemTypes/Composites/AluminumAlloy", 0.25f),
        ("/Game/Items/ItemTypes/Composites/Rubber", 0.25f),
        ("/Game/Items/ItemTypes/Composites/TungstenCarbide", 0.25f),
        ("/Game/Items/ItemTypes/Composites/ExplosivePowder", 0.25f),
        ("/Game/Items/ItemTypes/Composites/Graphene", 0.25f),
        ("/Game/Items/ItemTypes/Composites/Silicone", 0.25f),
        ("/Game/Items/ItemTypes/Composites/Steel", 0.25f),
        ("/Game/Items/ItemTypes/Composites/TitaniumAlloy", 0.25f),
        ("/Game/Items/ItemTypes/Composites/Diamond", 0.20f),
        ("/Game/Items/ItemTypes/Gases/Hydrogen", 0.20f),
        ("/Game/Items/ItemTypes/Gases/Nitrogen", 0.20f),
        ("/Game/Items/ItemTypes/Gases/Argon", 0.20f),
        ("/Game/Items/ItemTypes/Gases/Methane", 0.20f),
        ("/Game/Items/ItemTypes/Gases/Sulfur", 0.20f),
        ("/Game/Items/ItemTypes/Gases/Helium", 0.15f),
    };

    var mediumItems = new (string Path, float Weight)[]
    {
        ("/Game/Items/ItemTypes/Components/RTG_T2", 0.35f),
        ("/Game/Items/ItemTypes/Components/Battery_Large", 0.70f),
        ("/Game/Items/ItemTypes/Components/Solar_Medium", 0.75f),
        ("/Game/Items/ItemTypes/Components/Wind_Medium", 0.75f),
        ("/Game/Items/ItemTypes/Components/Generator", 0.70f),
        ("/Game/Items/ItemTypes/Components/StorageRack_Medium", 0.80f),
        ("/Game/Items/ItemTypes/Components/Storage_Tall_T2_T1x24_IT", 0.65f),
        ("/Game/Items/ItemTypes/Components/Storage_Ring_T2_T1x6", 0.60f),
        ("/Game/Items/ItemTypes/Components/MediumResourceCanister_IT", 0.65f),
        ("/Game/Items/ItemTypes/Components/MediumGasCanister_IT", 0.55f),
        ("/Game/Items/ItemTypes/Components/LiquidCanister_T2_IT", 0.60f),
        ("/Game/Items/ItemTypes/Components/BreadboardPrinter_T2", 0.55f),
        ("/Game/Items/ItemTypes/Components/Shredder_T2", 0.55f),
        ("/Game/Items/ItemTypes/Components/AutoCraneMedium_IT", 0.55f),
        ("/Game/Items/ItemTypes/Components/Oxygenator_T2", 0.50f),
        ("/Game/Items/ItemTypes/Components/Shelter_T2_IT", 0.35f),
        ("/Game/Items/ItemTypes/Components/Winch", 0.50f),
        ("/Game/Items/ItemTypes/Components/Splitter_3Way_IT", 0.55f),
        ("/Game/Items/ItemTypes/Components/Thruster_Consumable", 0.60f),
        ("/Game/Items/ItemTypes/Components/Thruster", 0.40f),
        ("/Game/Items/ItemTypes/Components/Paver_T2_IT", 0.50f),
        ("/Game/Items/ItemTypes/Components/DrillHead_T2_Strength_1", 0.55f),
        ("/Game/Items/ItemTypes/Components/DrillHead_T2_Strength_2", 0.45f),
        ("/Game/Items/ItemTypes/Components/DrillHead_T2_Strength_3", 0.35f),
    };

    var largeItems = new (string Path, float Weight)[]
    {
        ("/Game/Items/ItemTypes/Components/Smelter", 0.70f),
        ("/Game/Items/ItemTypes/Components/MineralExtractor", 0.65f),
        ("/Game/Items/ItemTypes/Components/ResourceCombiner_IT", 0.60f),
        ("/Game/Items/ItemTypes/Components/AtmosphericCondenser", 0.55f),
        ("/Game/Items/ItemTypes/Components/ResearchModule_Tier2", 0.65f),
        ("/Game/Items/ItemTypes/Components/Trade_Module", 0.55f),
        ("/Game/Items/ItemTypes/Components/BreadboardPrinter_T3", 0.55f),
        ("/Game/Items/ItemTypes/Components/Shredder_T3", 0.55f),
        ("/Game/Items/ItemTypes/Components/StorageRack_Large", 0.70f),
        ("/Game/Items/ItemTypes/Components/Storage_Tall_T3_T2x8_IT", 0.60f),
        ("/Game/Items/ItemTypes/Components/Storage_Tall_T3_T2x12_IT", 0.55f),
        ("/Game/Items/ItemTypes/Components/LargeResourceCanister_IT", 0.55f),
        ("/Game/Items/ItemTypes/Components/LargeGasCanister_IT", 0.50f),
        ("/Game/Items/ItemTypes/Components/LiquidCanister_T3_IT", 0.55f),
        ("/Game/Items/ItemTypes/Solar_Large_IT", 0.65f),
        ("/Game/Items/ItemTypes/Components/Wind_Large_IT", 0.65f),
        ("/Game/Items/ItemTypes/Components/Crane_Large", 0.45f),
        ("/Game/Items/ItemTypes/Components/ItemType_ExoRequestModule", 0.35f),
    };

    var xlItems = new (string Path, float Weight)[]
    {
        ("/Game/Items/ItemTypes/Components/Shredder_T4", 0.90f),
        ("/Game/Items/ItemTypes/Components/StorageRack_XL", 0.90f),
        ("/Game/Items/ItemTypes/Components/ExtraLargeResourceCanister_IT", 0.90f),
    };

    StructPropertyData BuildSpawner(string slotName, (string Path, float Weight)[] pool)
    {
        var sp = (StructPropertyData)DeepCloneProperty(asset, spawnerTemplate);
        sp.Value.OfType<NamePropertyData>().First(x => x.Name.ToString() == "SlotName").Value = FName.FromString(asset, slotName);

        var remainsUsable = sp.Value.OfType<BoolPropertyData>().FirstOrDefault(x => x.Name.ToString() == "bSlotRemainsUsableAfterItemHarvested");
        if (remainsUsable != null) remainsUsable.Value = true;

        var sit = sp.Value.OfType<StructPropertyData>().First(x => x.Name.ToString() == "SpawnedItemTypes");
        var pairArr = sit.Value.OfType<ArrayPropertyData>().First(x => x.Name.ToString() == "ItemProbabilityPairs");

        var newPairs = new List<PropertyData>();
        foreach (var entry in pool)
        {
            int clsIdx = ImportItemType(entry.Path);
            var pair = (StructPropertyData)DeepCloneProperty(asset, pairTemplate);
            pair.Value.OfType<ObjectPropertyData>().First(x => x.Name.ToString() == "ItemType").Value = new FPackageIndex(clsIdx);
            pair.Value.OfType<FloatPropertyData>().First(x => x.Name.ToString() == "Probability").Value = entry.Weight;
            newPairs.Add(pair);
        }
        pairArr.Value = newPairs.ToArray();
        return sp;
    }

    // Put all 17 slots (8S + 6M + 2L + 1XL) into PrimaryItemSpawners with matching S/M/L/XL loot pools.
    // Lua rolls each discovered backpack's tier (0..5) and removes items above its rolled tier.
    var allSpawners = new List<PropertyData>
    {
        BuildSpawner("ChildSlot01", smallItems),
        BuildSpawner("ChildSlot02", smallItems),
        BuildSpawner("ChildSlot03", smallItems),
        BuildSpawner("ChildSlot04", smallItems),
        BuildSpawner("ChildSlot05", smallItems),
        BuildSpawner("ChildSlot06", smallItems),
        BuildSpawner("ChildSlot07", smallItems),
        BuildSpawner("ChildSlot08", smallItems),
        BuildSpawner("MediumSlot1", mediumItems),
        BuildSpawner("MediumSlot2", mediumItems),
        BuildSpawner("MediumSlot3", mediumItems),
        BuildSpawner("MediumSlot4", mediumItems),
        BuildSpawner("MediumSlot5", mediumItems),
        BuildSpawner("MediumSlot6", mediumItems),
        BuildSpawner("LargeSlot1",  largeItems),
        BuildSpawner("LargeSlot2",  largeItems),
        BuildSpawner("XLSlot1",     xlItems),
        BuildSpawner("SmallSlot1",  smallItems),
        BuildSpawner("SmallSlot2",  smallItems),
        BuildSpawner("SmallSlot3",  smallItems),
        BuildSpawner("SmallSlot4",  smallItems),
        BuildSpawner("SmallSlot5",  smallItems),
        BuildSpawner("SmallSlot6",  smallItems),
        BuildSpawner("SmallSlot7",  smallItems),
        BuildSpawner("SmallSlot8",  smallItems),
        BuildSpawner("SmallSlot9",  smallItems),
        BuildSpawner("SmallSlot10", smallItems),
        BuildSpawner("SmallSlot11", smallItems),
        BuildSpawner("SmallSlot12", smallItems),
        BuildSpawner("SmallSlot13", smallItems),
        BuildSpawner("SmallSlot14", smallItems),
        BuildSpawner("SmallSlot15", smallItems),
        BuildSpawner("SmallSlot16", smallItems),
        BuildSpawner("SmallSlot17", smallItems),
        BuildSpawner("SmallSlot18", smallItems),
    };
    primaryArr.Value = allSpawners.ToArray();
    secondaryArr.Value = Array.Empty<PropertyData>();

    // Extend PrimaryItemNumberProbabilityCurve to 1..35 slots so upgraded world backpacks
    // (including Tier 5's curved 3x3 Small side pods) spawn rich S..XL loot!
    StructPropertyData curveProp = harvestable.Data.OfType<StructPropertyData>()
        .First(p => p.Name.ToString() == "PrimaryItemNumberProbabilityCurve");
    StructPropertyData editorCurve = curveProp.Value.OfType<StructPropertyData>().First();
    ArrayPropertyData keysArr = editorCurve.Value.OfType<ArrayPropertyData>().First(p => p.Name.ToString() == "Keys");
    StructPropertyData keyTemplate = (StructPropertyData)keysArr.Value[0];

    float[] weights = {
        0.03f, 0.03f, 0.06f, 0.10f, 0.18f, 0.30f, 0.45f, 0.60f,
        0.72f, 0.85f, 0.92f, 0.98f, 1.00f, 1.00f, 0.98f, 0.95f,
        0.92f, 0.88f, 0.84f, 0.80f, 0.76f, 0.72f, 0.68f, 0.64f,
        0.60f, 0.56f, 0.52f, 0.48f, 0.45f, 0.42f, 0.38f, 0.35f,
        0.32f, 0.28f, 0.25f
    };
    var newKeys = new List<PropertyData>();
    for (int k = 0; k < weights.Length; k++)
    {
        var keyStruct = (StructPropertyData)DeepCloneProperty(asset, keyTemplate);
        RichCurveKeyPropertyData rk = keyStruct.Value.OfType<RichCurveKeyPropertyData>().First();
        var keyVal = rk.Value;
        keyVal.Time = k + 1;
        keyVal.Value = weights[k];
        rk.Value = keyVal;
        newKeys.Add(keyStruct);
    }
    keysArr.Value = newKeys.ToArray();
}

static void BuildAstroCorpseDiscovery(string inPath, string outPath)
{
    UAsset asset = new UAsset(inPath, EngineVersion.VER_UE4_27);

    // AstroCorpse_Discovery ChildSlot01..08 sit at X=-44.45855, Y=-28.43/+30.55, Z=96.86..0.75 (CenterZ=48.81), Scale=0.25
    // Identical to BackpackRail shifted +3.0 in X!
    const float X = -44.45855f;
    const float MedWingY   = 76.0f;
    const float LargeWingY = 142.0f;
    const float SlotScale  = 0.25f;
    const float CenterZ    = 48.80677f;
    const float MedStepZ   = 40.0f;
    const float XLTopZ     = 218.0f;

    var existingUpdates = Array.Empty<(string, float, float, float)>();

    var newSlotsList = new List<SlotSpec>
    {
        new("MediumSlot1", "MediumSlot1_GEN_VARIABLE", "SCS_Node_BPProg_Med1",   false, 2, X, -MedWingY,   CenterZ + MedStepZ, SlotScale, 90f, 0f, 0f),
        new("MediumSlot2", "MediumSlot2_GEN_VARIABLE", "SCS_Node_BPProg_Med2",   false, 2, X, -MedWingY,   CenterZ,            SlotScale, 90f, 0f, 0f),
        new("MediumSlot3", "MediumSlot3_GEN_VARIABLE", "SCS_Node_BPProg_Med3",   false, 2, X, -MedWingY,   CenterZ - MedStepZ, SlotScale, 90f, 0f, 0f),
        new("MediumSlot4", "MediumSlot4_GEN_VARIABLE", "SCS_Node_BPProg_Med4",   true,  2, X, +MedWingY,   CenterZ + MedStepZ, SlotScale, 90f, 0f, 0f),
        new("MediumSlot5", "MediumSlot5_GEN_VARIABLE", "SCS_Node_BPProg_Med5",   true,  2, X, +MedWingY,   CenterZ,            SlotScale, 90f, 0f, 0f),
        new("MediumSlot6", "MediumSlot6_GEN_VARIABLE", "SCS_Node_BPProg_Med6",   true,  2, X, +MedWingY,   CenterZ - MedStepZ, SlotScale, 90f, 0f, 0f),
        new("LargeSlot1",  "LargeSlot1_GEN_VARIABLE",  "SCS_Node_BPProg_Large1", false, 3, X, -LargeWingY, CenterZ,            SlotScale, 0f, 90f, 90f),
        new("LargeSlot2",  "LargeSlot2_GEN_VARIABLE",  "SCS_Node_BPProg_Large2", true,  3, X, +LargeWingY, CenterZ,            SlotScale, 0f, 90f, 90f),
        new("XLSlot1",     "XLSlot1_GEN_VARIABLE",     "SCS_Node_BPProg_XL1",    false, 4, X, 0f,          XLTopZ,             SlotScale, 0f, 90f, 90f),
    };
    AddTier5SideSmallSlots(newSlotsList, "SmallSlot", X, XLTopZ, SlotScale);

    const float MedShellX = -38.2f;
    const float MedBayX   = -43.3f;
    const float LrgShellX = -36.0f;
    const float LrgBayX   = -40.9f;
    const float XLShellX  = -34.0f;
    const float XLBayX    = -38.9f;
    var backingPanels = new PanelSpec[]
    {
        new("BPProgPanelT1Shell", MedShellX, -MedWingY,   CenterZ, 0f, 0f, 0f, 0.100f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT1Bay",   MedBayX,   -MedWingY,   CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT2Shell", MedShellX, +MedWingY,   CenterZ, 0f, 0f, 0f, 0.100f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT2Bay",   MedBayX,   +MedWingY,   CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT3Shell", LrgShellX, -LargeWingY, CenterZ, 0f, 0f, 0f, 0.096f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT3Bay",   LrgBayX,   -LargeWingY, CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT4Shell", LrgShellX, +LargeWingY, CenterZ, 0f, 0f, 0f, 0.096f, 0.660f, 1.240f, false, false),
        new("BPProgPanelT4Bay",   LrgBayX,   +LargeWingY, CenterZ, 0f, 0f, 0f, 0.010f, 0.610f, 1.180f, true,  false),
        new("BPProgPanelT5Shell", XLShellX,  0f,          XLTopZ,  0f, 0f, 0f, 0.096f, 2.020f, 0.960f, false, false),
        new("BPProgPanelT5Bay",   XLBayX,    0f,          XLTopZ,  0f, 0f, 0f, 0.010f, 1.960f, 0.900f, true,  false),
    }.Concat(MakeTier5SidePanels(X, MedShellX, MedBayX, XLTopZ)).ToArray();

    ExpandBlueprintSlots(
        asset: asset,
        classExportName: "AstroCorpse_Discovery_C",
        itemSlotsContainerVarName: "Scene",
        leftTemplateSlotExportName: "ChildSlot01_GEN_VARIABLE",
        rightTemplateSlotExportName: "ChildSlot02_GEN_VARIABLE",
        templateScsVarName: "ChildSlot01",
        templateClassPropName: "ChildSlot01",
        makeArrayVarName: "K2Node_MakeArray_Array",
        templateMakeRefSlotName: "ChildSlot01",
        firstReturnValSuffix: 8,
        smallSlotScale: SlotScale,
        existingUpdates: existingUpdates,
        newSlots: newSlotsList.ToArray(),
        backingPanels: backingPanels
    );

    PopulateDiscoveryLootTables(asset);

    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
    asset.Write(outPath);
    Console.WriteLine($"Wrote {outPath} (Exports: {asset.Exports.Count})");
}

record SlotSpec(
    string VarName,
    string ExportName,
    string ScsNodeName,
    bool IsRight,
    int SlotTier,
    float X,
    float Y,
    float Z,
    float Scale,
    float? Pitch = null,
    float? Yaw = null,
    float? Roll = null);

record PanelSpec(
    string PanelName,
    float X,
    float Y,
    float Z,
    float Pitch,
    float Yaw,
    float Roll,
    float SX,
    float SY,
    float SZ,
    bool IsDarkBay,
    bool StartVisible);
