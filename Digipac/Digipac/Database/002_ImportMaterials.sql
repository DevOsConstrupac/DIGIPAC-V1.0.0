-- Importación idempotente del catálogo Construpac. Fuente: construpac4757690-listap1.csv
SET NOCOUNT ON;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1073')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1073',N'1073',N'',N'material para construccion',N'',N'Material 1073',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1097')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1097',N'1097',N'',N'ACERO',N'',N'Material 1097',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1262')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1262',N'MAT_RELL_GRE',N'',N'TIERRA',N'',N'Material 1262',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1317')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1317',N'ADHEBL_BCO40',N'',N'PEGAZULEJO',N'CEMIX',N'ADHEBLOCK BLANCO REGIONAL CEMIX 40 KG',N'Pieza',N'MXN',192.4500,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1774')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1774',N'411433',N'',N'ROLLO',N'',N'ADHECON N CUBETA 19L',N'Pieza',N'MXN',1622.8600,0.0000,16.0000,N'31201600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1772')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1772',N'1772',N'',N'PEGAZULEJO',N'',N'ADHEKUM PEGAZULEJO BLANCO 20 KG',N'Pieza',N'MXN',59.0000,0.0000,16.0000,N'31201601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1771')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1771',N'1771',N'',N'PEGAZULEJO',N'',N'ADHEKUM PEGAZULEJO GRIS 20 KG',N'Pieza',N'MXN',49.5000,0.0000,16.0000,N'31201601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1488')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1488',N'ADHESIVO_RA-444',N'',N'YESO',N'',N'ADHESIVO INYECTABLE RA-444 390 ML',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31201600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1551')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1551',N'ADHPSP_CEMIX20K',N'',N'PEGAPORCELANATO',N'CEMIX',N'ADHESIVO PSP PORCELANICO CEMIX 20 KG',N'Pieza',N'MXN',241.3793,0.0000,16.0000,N'31201600',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1643')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1643',N'31201600',N'',N'SELLADOR',N'CEMIX',N'ADHESIVO UNIVERSAL CEMIX 20 KG',N'Saco',N'MXN',143.9655,0.0000,16.0000,N'31201601',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1696')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1696',N'AD-ELE-BPR-20',N'',N'PASTA',N'ADHESSTUCOS',N'ADHESSTUCO ELEGANCE BLANCO PREMIUN 20 KG',N'Pieza',N'MXN',168.5408,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1694')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1694',N'AD-ELE-CHA-20',N'',N'PASTA',N'ADHESSTUCOS',N'ADHESSTUCO ELEGANCE CHAMPAGNE 20 KG',N'Pieza',N'MXN',157.4565,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1695')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1695',N'AD-ELE-VJ-20',N'',N'PASTA',N'ADHESSTUCOS',N'ADHESSTUCO ELEGANCE VERDE JADE 20 KG',N'Pieza',N'MXN',245.6900,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'550')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'550',N'ADO10_20COLOR',N'',N'ADOCRETO',N'',N'ADOCRETO 10X20X6 CM (COLOR) (50 PZA)',N'metro cuadrado',N'MXN',253.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'549')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'549',N'ADO10_20NAT',N'',N'ADOCRETO',N'',N'ADOCRETO 10X20X6 CM (NATURAL) (50 PZA)',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'548')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'548',N'ADOC_10X20X6',N'',N'ADOCRETO',N'',N'ADOCRETO 10X20X8 CM (COLOR) 50 PZS',N'metro cuadrado',N'MXN',310.5000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'551')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'551',N'ADO10_20NATU50',N'',N'ADOCRETO',N'',N'ADOCRETO 10X20X8 CM (NATURAL) (50 PZA)',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'554')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'554',N'ADOCR20_COLOR',N'',N'ADOCRETO',N'',N'ADOCRETO 20X20X6 CM (COLOR) (25 PZA)',N'metro cuadrado',N'MXN',266.0000,0.0000,16.0000,N'10412800',112.5000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'555')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'555',N'ADO20NATU_25',N'',N'ADOCRETO',N'',N'ADOCRETO 20X20X6 CM (NATURAL) (25 PZA)',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'556')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'556',N'ADO20COLOR_25',N'',N'ADOCRETO',N'',N'ADOCRETO 20X20X8 CM (COLOR) (25 PZA)',N'metro cuadrado',N'MXN',327.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'557')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'557',N'ADOCRE20_GRIS',N'',N'ADOCRETO',N'',N'ADOCRETO 20X20X8 CM (NATURAL) (25 PZA)',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'559')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'559',N'ADOCRUZMAYA20',N'',N'ADOCRETO',N'',N'ADOCRETO CRUZ MAYA DE 20X20X8 (COLOR) (25 PZA)',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'560')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'560',N'ADOCRUZMAYA20NATU25',N'',N'ADOCRETO',N'',N'ADOCRETO CRUZ MAYA DE 20X20X8 (NATURAL) (25 PZA)',N'metro cuadrado',N'MXN',261.2500,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1755')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1755',N'1755',N'',N'ADOCRETO',N'',N'ADOCRETO MARTELINADO 10 X 10 M2 (100 PZA X M2)',N'Pieza',N'MXN',450.0000,0.0000,16.0000,N'30171701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1754')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1754',N'1754',N'',N'ADOCRETO',N'',N'ADOCRETO MARTELINADO 10 X 20 M2 (50 PZA X M2)',N'Pieza',N'MXN',450.0000,0.0000,16.0000,N'30171701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1753')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1753',N'1753',N'',N'ADOCRETO',N'',N'ADOCRETO MARTELINADO 10 X 20 PORFIADO M2 (50 PZA X M2)',N'Pieza',N'MXN',450.0000,0.0000,16.0000,N'30171701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1752')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1752',N'1752',N'',N'ADOCRETO',N'',N'ADOCRETO MARTELINADO 20 X 20 M2 (25 PZA X M2)',N'Pieza',N'MXN',450.0000,0.0000,16.0000,N'30171701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1751')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1751',N'1751',N'',N'ADOCRETO',N'',N'ADOCRETO MARTELINADO 20 X 60 M2 (8.33 PZA X M3)',N'Pieza',N'MXN',450.0000,0.0000,16.0000,N'30171701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1750')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1750',N'1750',N'',N'ADOCRETO',N'',N'ADOCRETO MARTELINADO 40 X 60 M2 (4.16 PZA X M2)',N'Pieza',N'MXN',450.0000,0.0000,16.0000,N'30171701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'571')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'571',N'ADOCMODHUESO_53COLOR',N'',N'ADOCRETO',N'',N'ADOCRETO MODELO HUESO (COLOR) (53 PZA)',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'572')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'572',N'ADOCMODHUESO_53NATU',N'',N'ADOCRETO',N'',N'ADOCRETO MODELO HUESO (NATURAL) (53 PZA)',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'575')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'575',N'ADOCMODPANAL_50COLOR',N'',N'ADOCRETO',N'',N'ADOCRETO MODELO PANAL (COLOR) (50 PZA)',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'576')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'576',N'ADOCMODPANAL_50NATU',N'',N'ADOCRETO',N'',N'ADOCRETO MODELO PANAL (NATURAL) (50 PZA)',N'metro cuadrado',N'MXN',253.0000,0.0000,16.0000,N'10412800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'578')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'578',N'DESINFECTANTEPOWERK',N'',N'SANITIZANTE',N'',N'AEROSOL DESINFECTANTE POWER KLIN',N'Pieza',N'MXN',57.7569,0.0000,16.0000,N'53131626',2.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'580')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'580',N'ALAM06_031',N'',N'ACERO',N'',N'ALAMBRE GALVANIZADO NO. 6',N'Pieza',N'MXN',33.3095,0.0000,16.0000,N'31152200',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'581')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'581',N'ALAMGALV_16',N'',N'ACERO',N'',N'ALAMBRE GALVANIZADO No.16',N'Pieza',N'MXN',35.1888,0.0000,16.0000,N'31152200',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'583')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'583',N'ALAMREC_00',N'',N'ACERO',N'',N'ALAMBRE RECOCIDO',N'Pieza',N'MXN',21.9059,0.0000,16.0000,N'31152200',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'584')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'584',N'ALAM025_00',N'',N'ACERO',N'SIN MARCA',N'ALAMBRON 1/4',N'Pieza',N'MXN',19.0601,0.0000,16.0000,N'31152200',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1449')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1449',N'ANGULO_DE_ AMARRE',N'',N'YESO',N'',N'ANGULO DE AMARRE CALIBRE 26 (PZA)',N'Pieza',N'MXN',25.6136,0.0000,16.0000,N'30102300',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1238')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1238',N'Anticipo',N'',N'Productos varios',N'',N'Anticipo',N'Actividad',N'MXN',0.0000,0.0000,16.0000,N'84111506',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'542')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'542',N'PA94910',N'',N'Esmaltes',N'',N'ANTIOXI FLASH PRIMARIO ALQUIDÁLICO COLOR NEGRO',N'Pieza',N'MXN',97.4100,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1693')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1693',N'AD-APL-BCO-20',N'',N'PASTA',N'ADHESSTUCOS',N'APLANADO BLANCO 20 KG ADHESSTUCO',N'Pieza',N'MXN',162.6316,0.0000,16.0000,N'31201600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1784')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1784',N'30111601',N'',N'LOSAMAT',N'',N'APLANADO CEMIX BLANCO 40 KG',N'Pieza',N'MXN',281.9000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1610')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1610',N'SELL_AQUA25',N'',N'SELLADOR',N'SIN MARCA',N'AQUAPLUG OBTURADOR DE FUGAS 25K',N'Pieza',N'MXN',1338.2414,0.0000,16.0000,N'31211704',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1822')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1822',N'ARMJAU9_5.6MM',N'',N'Ferretería',N'SIN MARCA',N'ARMAZON No.9 CON JAULA 5.6MM PROFESIONAL',N'Pieza',N'MXN',34.4600,0.0000,16.0000,N'95141702',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'585')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'585',N'ARME012_00',N'',N'ACERO',N'',N'ARMEX 12 (12X12X4)',N'Pieza',N'MXN',140.1639,0.0000,16.0000,N'30111903',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'587')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'587',N'ARME015_00',N'',N'ACERO',N'',N'ARMEX 15 (15X15X4)',N'Pieza',N'MXN',130.5322,0.0000,16.0000,N'30111903',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'588')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'588',N'ARME020_00',N'',N'ACERO',N'',N'ARMEX 20 (15X20X4)',N'Pieza',N'MXN',135.2558,0.0000,16.0000,N'30111903',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'589')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'589',N'MADBP23825_52',N'',N'MADERA',N'',N'BARROTE PINO 1.5'''' X 3'''' X 2.50 MT',N'Pieza',N'MXN',46.0449,0.0000,16.0000,N'11121616',6.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1544')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1544',N'ADHESIVO_AZUL_22.7',N'',N'YESO',N'',N'BASECOAT AZUL MAPEI 22.7KG',N'Pieza',N'MXN',320.1100,0.0000,16.0000,N'31201618',22.7000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1401')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1401',N'B1_BASTIDOR',N'',N'LOSAMAT',N'',N'BASTIDOR B1',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121311',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1402')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1402',N'B3 BASTIDOR',N'',N'LOSAMAT',N'',N'BASTIDOR B3',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121311',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'591')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'591',N'BAMGGDE_52',N'',N'BATEA',N'',N'BATEA MEXICANA GRANITO GRANDE',N'Pieza',N'MXN',629.9999,0.0000,16.0000,N'52141611',42.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'592')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'592',N'BAMGMED_52',N'',N'BATEA',N'',N'BATEA MEXICANA GRANITO MEDIANA',N'Pieza',N'MXN',580.0000,0.0000,16.0000,N'52141611',32.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'596')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'596',N'BAYGCHI_52',N'',N'BATEA',N'',N'BATEA YUCATECA GRANITO CHICA',N'Pieza',N'MXN',529.7489,0.0000,16.0000,N'52141611',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'597')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'597',N'BAYGGDE_52',N'',N'BATEA',N'',N'BATEA YUCATECA GRANITO GRANDE',N'Pieza',N'MXN',630.0000,0.0000,16.0000,N'52141611',42.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'598')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'598',N'BAYGMED_52',N'',N'BATEA',N'',N'BATEA YUCATECA GRANITO MEDIANA',N'Pieza',N'MXN',580.0000,0.0000,16.0000,N'52141611',32.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1658')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1658',N'BIODG_900LT',N'',N'CONTENEDORES PLASTICO',N'.',N'BIODIGESTOR',N'Pieza',N'MXN',6369.8190,0.0000,16.0000,N'47101538',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'605')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'605',N'BLOC010_10',N'',N'BLOCK',N'MAPSA',N'BLOCK 10X20X40 MAPSA',N'Pieza',N'MXN',7.9803,0.0000,16.0000,N'30131507',10.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'606')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'606',N'BLOC010_15',N'',N'BLOCK',N'MITZA',N'BLOCK 10X20X40 MITZA',N'Pieza',N'MXN',8.4400,0.0000,16.0000,N'30131507',10.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'608')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'608',N'BLOC010_20',N'',N'BLOCK',N'',N'BLOCK 10X20X40 PROCON',N'Pieza',N'MXN',8.0990,0.0000,16.0000,N'30131507',10.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'611')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'611',N'BLOC012_10',N'',N'BLOCK',N'MAPSA',N'BLOCK 12X20X40 MAPSA',N'Pieza',N'MXN',9.3987,0.0000,16.0000,N'30131507',11.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'612')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'612',N'BLOC012_15',N'',N'BLOCK',N'MITZA',N'BLOCK 12X20X40 MITZA',N'Pieza',N'MXN',9.2347,0.0000,16.0000,N'30131507',11.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'613')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'613',N'BLOC012_20',N'',N'BLOCK',N'',N'BLOCK 12X20X40 PROCON',N'Pieza',N'MXN',8.3302,0.0000,16.0000,N'30131507',11.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'614')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'614',N'BLOCMAZ15_09',N'',N'BLOCK',N'',N'BLOCK 15 MACIZO (SIN HUECO)',N'Pieza',N'MXN',22.2500,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'615')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'615',N'BLOC015_17',N'',N'BLOCK',N'',N'BLOCK 15X20X40',N'Pieza',N'MXN',8.9912,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'616')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'616',N'BLOC015BR_20',N'',N'BLOCK',N'',N'BLOCK 15X20X40 COMERCIAL ROJO PROCON',N'Pieza',N'MXN',8.4599,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'617')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'617',N'BLOCK15_10',N'',N'BLOCK',N'MAPSA',N'BLOCK 15X20X40 MAPSA',N'Pieza',N'MXN',9.2382,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'618')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'618',N'BLOC015_15',N'',N'BLOCK',N'MITZA',N'BLOCK 15X20X40 MITZA',N'Pieza',N'MXN',10.0400,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'619')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'619',N'BLOC015_20',N'',N'BLOCK',N'',N'BLOCK 15X20X40 PROCON AZUL',N'Pieza',N'MXN',9.0123,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'621')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'621',N'BLOC20_10',N'',N'BLOCK',N'MAPSA',N'BLOCK 20X20X40 MAPSA',N'Pieza',N'MXN',13.4782,0.0000,16.0000,N'30131507',17.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'622')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'622',N'BLOC20_15',N'',N'BLOCK',N'MITZA',N'BLOCK 20X20X40 MITZA',N'Pieza',N'MXN',14.0610,0.0000,16.0000,N'30131507',17.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1205')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1205',N'BLOCK_20_PREDEC',N'',N'BLOCK',N'',N'BLOCK 20X20X40 PREDECO',N'Pieza',N'MXN',13.9310,0.0000,16.0000,N'30131507',17.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'623')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'623',N'BLOC20_20',N'',N'BLOCK',N'',N'BLOCK 20X20X40 PROCON',N'Pieza',N'MXN',15.0000,0.0000,16.0000,N'30131507',17.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'624')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'624',N'blockcara_15',N'',N'BLOCK',N'',N'BLOCK CARA DE PIEDRA 15 X20 X 40',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',17.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'625')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'625',N'BLOCDES_14',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO',N'Pieza',N'MXN',2.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1327')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1327',N'BLOC_MSA_DESP_10_001',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 10X20X40 MAPSA',N'Pieza',N'MXN',8.6000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1339')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1339',N'BLOC_CM_DESP_10_01',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 10X20X40 MAYUCSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1333')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1333',N'BLOC_MT_DESP_12_01',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 10X20X40 MITZA',N'Pieza',N'MXN',9.0422,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1344')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1344',N'BLOC_PD_DESP_10_01',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 10X20X40 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1700')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1700',N'1700',N'',N'BLOCK',N'PROCON',N'BLOCK DESPUNTADO 10X20X40 PROCON',N'Pieza',N'MXN',8.9000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1328')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1328',N'BLOC_MSA_DESP_12_002',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 12X20X40 MAPSA',N'Pieza',N'MXN',9.5600,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1340')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1340',N'BLOC_CM_DESP_12_02',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 12X20X40 MAYUCSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1334')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1334',N'BLOC_MT_DESP_12_02',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 12X20X40 MITZA',N'Pieza',N'MXN',9.8500,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1345')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1345',N'BLOC_PD_DESP_12_02',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 12X20X40 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1701')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1701',N'1701',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 12X20X40 PROCON',N'Pieza',N'MXN',8.9000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1616')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1616',N'1616',N'',N'BLOCK',N'PROCON',N'BLOCK DESPUNTADO 15X20X40 COMERCIAL ROJO PROCON',N'Pieza',N'MXN',8.4600,0.0000,16.0000,N'30131507',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1329')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1329',N'BLOC_MSA_DESP_15_003',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 15X20X40 MAPSA',N'Pieza',N'MXN',10.0350,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1341')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1341',N'BLOC_CM_DESP_15_03',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 15X20X40 MAYUCSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1335')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1335',N'BLOC_MT_DESP_12_03',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 15X20X40 MITZA',N'Pieza',N'MXN',10.6838,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1346')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1346',N'BLOC_PD_DESP_15_03',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 15X20X40 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1330')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1330',N'BLOC_MSA_DESP_20_004',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 20X20X40 MAPSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1336')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1336',N'BLOC_MT_DESP_12_04',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 20X20X40 MITZA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1348')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1348',N'BLOC_PD_DESP_20_05',N'',N'BLOCK',N'',N'BLOCK DESPUNTADO 20X20X40 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'626')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'626',N'BOLSRAF_52',N'',N'BOLSA RAFIA',N'',N'BOLSA DE RAFIA',N'Pieza',N'MXN',5.3497,0.0000,16.0000,N'24111511',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1642')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1642',N'BRAF_25',N'',N'BOLSA DE RAFIA',N'',N'BOLSA DE RAFIA 25KG',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'24111511',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1473')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1473',N'Bolsa_Medio-Saco',N'',N'BOLSA RAFIA',N'',N'BOLSA DE RAFIA UNICAMENTE PARA MEDIO SACO DE CEMENTO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'24111511',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'628')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'628',N'BOLSAPARA_ESCOMBRO',N'',N'BOLSA RAFIA',N'',N'BOLSA PARA ESCOMBRO',N'Pieza',N'MXN',3.8800,0.0000,16.0000,N'24111511',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1552')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1552',N'BOQUILLA_CEMIXBCO5K',N'',N'BOQUILLA',N'CEMIX',N'BOQUILLEX CEMIX 5KG BLANCO',N'Pieza',N'MXN',180.0000,0.0000,16.0000,N'31201602',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'633')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'633',N'BOVE15_10',N'',N'BOVEDILLA',N'MAPSA',N'BOVEDILLA 15X25X56 MAPSA',N'Pieza',N'MXN',18.0974,0.0000,16.0000,N'30131507',22.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'632')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'632',N'BOVE15_52',N'',N'BOVEDILLA',N'',N'BOVEDILLA 15X25X56 MAYUCSA',N'Pieza',N'MXN',17.9000,0.0000,16.0000,N'30131507',22.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'634')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'634',N'BOVE15_15',N'',N'BOVEDILLA',N'MITZA',N'BOVEDILLA 15X25X56 MITZA',N'Pieza',N'MXN',19.4701,0.0000,16.0000,N'30131507',22.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1206')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1206',N'BOVE_15_PREDEC',N'',N'BOVEDILLA',N'',N'BOVEDILLA 15X25X56 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',22.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'635')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'635',N'BOVE15_20',N'',N'BOVEDILLA',N'',N'BOVEDILLA 15X25X56 PROCON',N'Pieza',N'MXN',17.5492,0.0000,16.0000,N'30131507',22.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'638')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'638',N'BOVE20_10',N'',N'BOVEDILLA',N'MAPSA',N'BOVEDILLA 20X25X56 MAPSA',N'Pieza',N'MXN',26.3700,0.0000,16.0000,N'30131507',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'639')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'639',N'BOVE20_15',N'',N'BOVEDILLA',N'MITZA',N'BOVEDILLA 20X25X56 MITZA',N'Pieza',N'MXN',25.6401,0.0000,16.0000,N'30131507',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'640')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'640',N'BOVEPA20_20',N'',N'BOVEDILLA',N'PROCON',N'BOVEDILLA 20X25X56 PROCON',N'Pieza',N'MXN',23.6900,0.0000,16.0000,N'13111049',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'641')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'641',N'BOVE24_10',N'',N'BOVEDILLA',N'MAPSA',N'BOVEDILLA 24X25X56 MAPSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',27.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'642')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'642',N'BOVE24_15',N'',N'BOVEDILLA',N'MITZA',N'BOVEDILLA 24X25X56 MITZA',N'Pieza',N'MXN',44.2000,0.0000,16.0000,N'30131507',27.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'643')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'643',N'BOVE30_10',N'',N'BOVEDILLA',N'MAPSA',N'BOVEDILLA 30X25X56 MAPSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',29.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'644')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'644',N'BOVE30_15',N'',N'BOVEDILLA',N'MITZA',N'BOVEDILLA 30X25X56 MITZA',N'Pieza',N'MXN',57.0800,0.0000,16.0000,N'30131507',36.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'645')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'645',N'BOVE30_20',N'',N'BOVEDILLA',N'',N'BOVEDILLA 30X25X56 PROCON',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',29.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1331')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1331',N'BOV_MSA_DESP_15_001',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 15X25X56 MAPSA',N'Pieza',N'MXN',18.7700,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1343')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1343',N'BOV_CM_DESP_10_05',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 15X25X56 MAYUCSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1337')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1337',N'BOV_MT_DESP_15_01',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 15X25X56 MITZA',N'Pieza',N'MXN',20.8135,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1349')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1349',N'BOV_PD_DESP_15_01',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 15X25X56 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1602')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1602',N'BOV_PRO_DESP_15_001',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 15X25X56 PROCON',N'Pieza',N'MXN',17.3400,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1332')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1332',N'BOV_MSA_DESP_20_002',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 20X25X56 MAPSA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1338')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1338',N'BOV_MT_DESP_20_02',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 20X25X56 MITZA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1350')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1350',N'BOV_PD_DESP_20_02',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 20X25X56 PREDECO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1783')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1783',N'1783',N'',N'BLOCK',N'',N'BOVEDILLA DESPUNTADA 24X25X56 MITZA',N'Pieza',N'MXN',37.6600,0.0000,16.0000,N'30103619',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1651')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1651',N'BOVDESP_MIT30',N'',N'BOVEDILLA',N'',N'BOVEDILLA DESPUNTADA 30X25X56 MITZA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30131507',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1162')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1162',N'BOV15_63_123',N'',N'BOVEDILLA',N'',N'BOVEDILLA POLIESTIRENO 1.23 X .63 X .15',N'Pieza',N'MXN',86.7500,0.0000,16.0000,N'13111049',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'664')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'664',N'BOVP2061_02',N'',N'BOVEDILLA',N'',N'BOVEDILLA POLIESTIRENO 1.23 X .63 X .20',N'Pieza',N'MXN',116.2604,0.0000,16.0000,N'13111049',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'665')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'665',N'BOVP2460_02',N'',N'BOVEDILLA',N'',N'BOVEDILLA POLIESTIRENO 1.23 X .63 X .24',N'Pieza',N'MXN',146.3535,0.0000,16.0000,N'13111049',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'659')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'659',N'BOVP3061_02',N'',N'BOVEDILLA',N'',N'BOVEDILLA POLIESTIRENO 1.23 X .63 X .30',N'Pieza',N'MXN',174.3525,0.0000,16.0000,N'13111049',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1823')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1823',N'1823',N'',N'CEMENTO',N'BRICKAFFIX',N'BRICKAFFIX 2.5 KG',N'Pieza',N'MXN',145.6900,0.0000,16.0000,N'31201601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1116')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1116',N'A00688',N'',N'Ferretería',N'',N'BROCHA DE 5''''',N'Pieza',N'MXN',45.8000,0.0000,16.0000,N'31211904',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1666')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1666',N'1666',N'',N'LOSAMAT',N'',N'BROCHA NO. 4',N'Pieza',N'MXN',42.3103,0.0000,16.0000,N'31211904',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1157')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1157',N'c1107_grout',N'',N'CEMENTO',N'',N'C-1107 GROUT 22.7KG',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30111601',22.0700,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1410')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1410',N'CU_CABLE NO 8',N'',N'LOSAMAT',N'',N'CABLE CU. DESNUDO CAL. 8',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'26121600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1607')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1607',N'CADGAL_516',N'',N'ESE',N'',N'CADENA GALVANIZADA DE 5/16'''' ML',N'Metro',N'MXN',86.6250,0.0000,16.0000,N'31151600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1578')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1578',N'PASRED_001',N'',N'LOSAMAT',N'',N'CAJA DE PASTA REDIMIX YESO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30111701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1558')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1558',N'CATEH0001',N'',N'TUPSSA',N'',N'CAJITA DE TERMINAL PARA PUNTA CABLE HEMBRA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121405',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1559')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1559',N'CATEM0001',N'',N'TUPSSA',N'',N'CAJITA DE TERMINAL PARA PUNTA CABLE MACHO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121405',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'667')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'667',N'CALEM25_03',N'',N'CAL',N'',N'CAL EMBOLSADA',N'Pieza',N'MXN',33.6200,0.0000,16.0000,N'30111604',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1679')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1679',N'CAL_MSACO',N'',N'CAL',N'MITZA',N'CAL HIDRATADA 1/2 SACO',N'Pieza',N'MXN',41.8006,0.0000,16.0000,N'',0.0000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1269')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1269',N'CALHIDR_25',N'',N'CAL',N'',N'CAL HIDRATADA SACO 25KG',N'Pieza',N'MXN',83.6012,0.0000,16.0000,N'30111604',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1063')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1063',N'CALKG_13',N'',N'CAL',N'',N'CAL POR KILO',N'Kilogramo',N'MXN',3.3440,0.0000,16.0000,N'30111604',1.0000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1446')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1446',N'CANAL_DE_AMARRE_4.10',N'',N'YESO',N'',N'CANAL DE AMARRE 4.10 X 3.05 CALIBRE 26 (PZA)',N'Pieza',N'MXN',42.9601,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1447')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1447',N'CANAL _DE _AMARRE _6.35',N'',N'YESO',N'',N'CANAL DE AMARRE 6.35 X 3.05 CALIBRE 26 (PZA)',N'Pieza',N'MXN',54.2899,0.0000,16.0000,N'30102300',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1448')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1448',N'CANAL _LISTON _6.35',N'',N'YESO',N'',N'CANAL LISTON 6.35 X 3.05 CALIBRE 26 (PZA)',N'Pieza',N'MXN',44.8300,0.0000,16.0000,N'39131714',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1276')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1276',N'CAN_LARG',N'',N'LOSAMAT',N'',N'CANALETA DE CARGA CALIBRE 22 (PZA)',N'Pieza',N'MXN',43.9400,0.0000,16.0000,N'30102300',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1570')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1570',N'CANLISGAL_116',N'',N'LOSAMAT',N'',N'CANALETA LISTON GALVANIZADO 1X1X6',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39131714',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1606')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1606',N'CANDADO_75',N'',N'ESE',N'',N'CANDADO ANTIPALANCA 75MM',N'Pieza',N'MXN',329.5300,0.0000,16.0000,N'46171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1605')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1605',N'CANDADO_20',N'',N'ESE',N'',N'CANDADO DE HIERRO LATON 20MM',N'Pieza',N'MXN',21.9333,0.0000,16.0000,N'46171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1604')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1604',N'CANDADO_50',N'',N'ESE',N'',N'CANDADO DE HIERRO LATON 50MM',N'Pieza',N'MXN',62.3000,0.0000,16.0000,N'46171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1515')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1515',N'1515',N'',N'LOSAMAT',N'',N'CARGO POR SEGURO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1801')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1801',N'1801',N'',N'ADOCRETO',N'',N'CELOSIA ABOCINADA BASALTEX DE 45 X 8 X 15 CM (28 PZAS X M2)',N'Pieza',N'MXN',1370.0000,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1756')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1756',N'1756',N'',N'ADOCRETO',N'',N'CELOSIA CIRCULAR 19 X 19 X 8 CM PZA',N'Pieza',N'MXN',55.6187,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1726')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1726',N'CELOC_20X20',N'',N'ADOCRETO',N'',N'CELOSIA DE CONCRETO 20 X 20',N'Pieza',N'MXN',52.5000,0.0000,16.0000,N'30161500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1699')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1699',N'1699',N'',N'ADOCRETO',N'.',N'CELOSIA DE CONCRETO 40 X 40 CM',N'Pieza',N'MXN',120.0000,0.0000,16.0000,N'30161500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1218')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1218',N'CELOSIA_PREFAV',N'',N'ADOCRETO',N'',N'CELOSIA DE CONCRETO GRIS MOD TULUM 25X25X8',N'Pieza',N'MXN',80.0000,0.0000,16.0000,N'30161500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1805')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1805',N'1805',N'',N'ADOCRETO',N'',N'CELOSIA LORETO BASALTEX DE 44.5 X 34 X 12 CM (6.6 PZAS X M2)',N'Pieza',N'MXN',1740.0000,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1759')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1759',N'1759',N'',N'ADOCRETO',N'',N'CELOSIA PAPAGAYO II 20 X 20 X 10 CM PZA',N'Pieza',N'MXN',63.0000,0.0000,16.0000,N'30111500',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1758')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1758',N'1758',N'',N'ADOCRETO',N'',N'CELOSIA RED 20 X 20 X 6 CM PZA',N'Pieza',N'MXN',57.7474,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1760')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1760',N'1760',N'',N'ADOCRETO',N'',N'CELOSIA ROMA 20 X 20 X 10 CM PZA',N'Pieza',N'MXN',61.7508,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1802')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1802',N'1802',N'',N'ADOCRETO',N'',N'CELOSIA TRM II BASALTEX DE 20 X 20 X 7.5 CM (25 PZAS X M2)',N'Pieza',N'MXN',1320.0000,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1804')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1804',N'1804',N'',N'ADOCRETO',N'',N'CELOSIA TRM III BASALTEX DE 20 X 20 X 20 CM (25 PZAS X M2)',N'Pieza',N'MXN',1710.0000,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1803')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1803',N'1803',N'',N'ADOCRETO',N'',N'CELOSIA TRM III BASALTEX DE 20 X 20 X 7.5 CM (25 PZAS X M2)',N'Pieza',N'MXN',1320.0000,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1757')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1757',N'1757',N'',N'ADOCRETO',N'',N'CELOSIA VISTA 20 20 X 20 X 6 CM PZA',N'Pieza',N'MXN',56.4575,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1603')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1603',N'CEMENTANTIHU_25',N'',N'CEMENTOS',N'CEMEX',N'CEMENTO ANTIHUMEDAD CEMEX 25KG',N'Pieza',N'MXN',137.3200,0.0000,16.0000,N'30111601',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1268')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1268',N'CEM_BCO_25',N'',N'CEMENTOS',N'',N'CEMENTO BLANCO 25 KG',N'Pieza',N'MXN',198.2616,0.0000,16.0000,N'30111601',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1274')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1274',N'CEM_PORKILO',N'',N'CEMENTOS',N'',N'CEMENTO BLANCO POR KILO',N'Pieza',N'MXN',7.9305,0.0000,16.0000,N'30111601',1.0000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'682')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'682',N'CEGR50_01',N'',N'CEMENTOS',N'APASCO',N'CEMENTO GRIS 50 KG APASCO-HOLCIM',N'Pieza',N'MXN',210.1496,0.0000,16.0000,N'30111601',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'687')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'687',N'CEMEMB_69',N'',N'CEMENTOS',N'',N'CEMENTO GRIS 50 KG EMBOLSADO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30111601',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'690')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'690',N'CEGR50_11',N'',N'CEMENTOS',N'CEMEX',N'CEMENTO GRIS 50 KG MAYA',N'Pieza',N'MXN',198.2759,0.0000,16.0000,N'30111601',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1316')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1316',N'CEM_GRISJAGUAR_50',N'',N'CEMENTOS',N'COMERCIAL',N'CEMENTO GRIS JAGUAR 50 KG',N'Pieza',N'MXN',170.6964,0.0000,16.0000,N'30111601',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1533')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1533',N'CEMENTO_MAGNO-25KG',N'',N'CEMENTO',N'',N'CEMENTO GRIS MAGNO 25 KG',N'Pieza',N'MXN',84.8708,0.0000,16.0000,N'30111601',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1530')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1530',N'MAYA_25KG',N'',N'CEMENTOS',N'',N'CEMENTO GRIS MAYA 25 KG',N'Pieza',N'MXN',99.1379,0.0000,16.0000,N'30111601',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1195')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1195',N'cem_gris_medio',N'',N'CEMENTOS',N'',N'CEMENTO GRIS MEDIO SACO',N'Pieza',N'MXN',105.0748,0.0000,16.0000,N'30111601',25.0000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1796')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1796',N'1796',N'',N'CEMENTO',N'CEMEX',N'CEMENTO GRIS NAUYACA 25 KG',N'Pieza',N'MXN',81.8969,0.0000,16.0000,N'30111601',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1062')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1062',N'1062',N'',N'CEMENTOS',N'',N'CEMENTO GRIS POR KILO',N'Kilogramo',N'MXN',4.2030,0.0000,16.0000,N'30111601',1.0000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1769')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1769',N'1769',N'',N'CEMENTO',N'',N'CEMENTO INTELIGENTE BLANCO PEGADURO 1 KG',N'Pieza',N'MXN',63.6637,0.0000,16.0000,N'30131500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1786')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1786',N'1786',N'',N'CEMENTOS',N'',N'CEMEX MULTIPLAST BCO 25 KG',N'Pieza',N'MXN',176.7241,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1734')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1734',N'CBC_20',N'',N'YESO',N'CEMIX',N'CEMIX BASECOAT GRIS 20K',N'Saco',N'MXN',325.0000,0.0000,16.0000,N'30111504',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1391')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1391',N'CEMIX_PEGA',N'',N'CEMENTO',N'CEMIX',N'CEMIX PEGA PISOS Y MARMOL BCO 20 KG',N'Pieza',N'MXN',75.8597,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1388')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1388',N'Cemix_Porcelanico',N'',N'PEGAPORCELANATO',N'CEMIX',N'CEMIX PORCELANICO FORMATOS GRANDES 20 KG',N'Pieza',N'MXN',294.0000,0.0000,16.0000,N'31201600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'699')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'699',N'THERMOCEP_09',N'',N'CEPILLO',N'',N'CEPILLO APLICADOR IXTLE 10 C/MANGO (PZ)',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'12164900',3.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1829')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1829',N'CACPP01S',N'',N'PINTURA',N'',N'CEPILLO DE MANO PARA PICAR PINTURA SINTETICO',N'Pieza',N'MXN',39.0900,0.0000,16.0000,N'27113000',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1165')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1165',N'chaflan_mad',N'',N'SIN CLASIFICAR',N'',N'CHAFLAN MADERA 1 X 1 X 2.5',N'Pieza',N'MXN',9.0000,0.0000,16.0000,N'11121616',0.2400,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1467')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1467',N'CHA_LUPA',N'',N'Ferretería',N'',N'CHALUPA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121330',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'700')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'700',N'CHUKUM01_53',N'',N'CHUKUM',N'',N'CHUKUMPAC GALON 20 LITROS',N'Pieza',N'MXN',161.0407,0.0000,16.0000,N'31211600',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'701')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'701',N'MADCIM15_52',N'',N'MADERA',N'',N'CIMBRAPLAY 15MM',N'Pieza',N'MXN',375.5769,0.0000,16.0000,N'11121616',20.2800,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'702')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'702',N'CIMPLAY_19MM',N'',N'MADERA',N'',N'CIMBRAPLAY 18MM',N'Pieza',N'MXN',421.8839,0.0000,16.0000,N'11121617',27.4800,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'704')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'704',N'CIMPLAY_6CM',N'',N'MADERA',N'',N'CIMBRAPLAY 9MM',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11121617',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1354')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1354',N'PIECHAP_PZA',N'',N'MATERIAL',N'',N'CIMENTACION CHAPA PZA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11111600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1442')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1442',N'CINTA DE FIBRA_4 X 45 M',N'',N'YESO',N'',N'CINTA DE FIBRA DE VIDRIO 4 X 45 M (ROLLO)',N'Pieza',N'MXN',76.7100,0.0000,16.0000,N'31201507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1596')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1596',N'1596',N'',N'LOSAMAT',N'',N'CINTA METALICA PARA SELLADO PARA NERVADURAS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31201600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1478')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1478',N'1478',N'Clavo-doble',N'ACERO',N'',N'CLAVO DOBLE CABEZA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31162000',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'710')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'710',N'CLACON100_00',N'',N'ACERO',N'',N'CLAVO ESTANDAR 1''''',N'Pieza',N'MXN',41.0045,0.0000,16.0000,N'31162000',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'706')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'706',N'CLASTD250_00',N'',N'ACERO',N'',N'CLAVO ESTANDAR 2 1/2''''',N'Pieza',N'MXN',23.5568,0.0000,16.0000,N'31162000',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'709')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'709',N'CLASTD400_00',N'',N'ACERO',N'',N'CLAVO ESTANDAR 4''''',N'Pieza',N'MXN',23.7524,0.0000,16.0000,N'31162000',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'711')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'711',N'CLACON250_00',N'',N'ACERO',N'',N'CLAVO PARA CONCRETO 2 1/2'''' (ACERADO)',N'Pieza',N'MXN',46.4060,0.0000,16.0000,N'31162000',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'714')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'714',N'CLACON400_00',N'',N'ACERO',N'',N'CLAVO PARA CONCRETO 4'''' 
(ACERADO)',N'Pieza',N'MXN',46.7649,0.0000,16.0000,N'31162000',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1490')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1490',N'CONCRURET1/4',N'',N'IMPERMEABILIZANTE',N'',N'CONCRET U 1/4 SL URETANO CEMENTICO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1244')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1244',N'concret_aparen20kg',N'',N'CEMENTO',N'',N'CONCRETO APARENTE COP GRIS 20KG',N'Pieza',N'MXN',269.5100,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1724')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1724',N'1724',N'',N'LOSAMAT',N'SIN MARCA',N'CONCRETO ASFALTICO',N'Metro cúbico',N'MXN',3000.0000,0.0000,16.0000,N'30111509',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'123')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'123',N'CEPRE250_13',N'',N'CEMENTO',N'',N'CONCRETO PREMEZCLADO 250 kg/cm2 rev 14mm',N'Metro cúbico',N'MXN',0.0000,0.0000,0.0000,N'30111505',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1192')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1192',N'CONC_200',N'',N'CEMENTO',N'',N'CONCRETO PREMEZCLADO REV 14 F´C 200',N'Metro cúbico',N'MXN',2855.0000,0.0000,16.0000,N'30111505',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1403')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1403',N'DER_ LINE BASTIDOR',N'',N'LOSAMAT',N'',N'CONECTOR DERIVADOR A LINEA VIVA PERICO CAL. 8-2/0',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31121311',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1395')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1395',N'EST_ CONECTOR',N'',N'LOSAMAT',N'',N'CONECTOR ESTRIBO ACSR CAL. 4 4/0',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121311',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1489')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1489',N'CROWNSHI320',N'',N'IMPERMEABILIZANTE',N'',N'CROWN SHIELD 320 RESINA EPOXICA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1409')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1409',N'PR 200_CRUCETA',N'',N'LOSAMAT',N'',N'CRUCETA PR-200',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39122109',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1399')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1399',N'PT-200_CRUCETA',N'',N'LOSAMAT',N'',N'CRUCETA PT-200',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39122109',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1365')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1365',N'SEP_0001',N'',N'LOSAMAT',N'',N'CRUCETAS 5MM BOLSA 100 PZA',N'Pieza',N'MXN',96.0000,0.0000,16.0000,N'31162314',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1799')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1799',N'1799',N'',N'ADOCRETO',N'',N'CRUZ MAYA BASALTEX 30 X 30 X 6 CM (11 PZAS X M2)',N'Pieza',N'MXN',311.1100,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1561')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1561',N'PINTVINBCO_19',N'',N'PINTURA',N'',N'CUBETA DE PINTURA VINILICA 19 LTS COLOR BLANCO',N'Pieza',N'MXN',997.8800,0.0000,16.0000,N'31211704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1730')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1730',N'1730',N'',N'Productos varios',N'',N'CUTER',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1383')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1383',N'1383',N'',N'LOSAMAT',N'',N'DEVOLUCION DE RETENCIONES EFECTUADAS A TRAVÉS DE NOTAS DE CRÉDITO 5% FONDO DE GARANTIA Y 5% DE OBRERO PATRONAL DEL CONTRATO SBC0125',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'80101500',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'721')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'721',N'DUELPP10240_52',N'',N'DUELA',N'',N'DUELA 1 x 4 x 8.25 10 CM',N'Pieza',N'MXN',43.0000,0.0000,16.0000,N'30161702',4.1700,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1713')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1713',N'CRUC_ ING',N'',N'LOSAMAT',N'',N'EJECUCION DE LOS CRUCES BAJO LA VIA, ACORDE A LA INGENIERIA O BOLETIN QUE SE LE HACE LLEGAR EN EL CATÁLOGO, LOS CRUCES DEBERAN SER DE EXTREMO A EXTREMO DE VIAS EXTERIORES',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1398')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1398',N'TEN MIN_EMPALME',N'',N'LOSAMAT',N'',N'EMPALME TENSION MINIMA CAL 3/0',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121409',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1710')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1710',N'ENV_ESP02',N'',N'MANIOBRA RAFIA',N'',N'ENVIO ESPECIAL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'722')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'722',N'ESC12_13',N'',N'ACERO',N'',N'ESCALERILLA 12X2',N'Pieza',N'MXN',78.5163,0.0000,16.0000,N'30111903',3.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'723')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'723',N'ESCA15_13',N'',N'ACERO',N'',N'ESCALERILLA 15X2',N'Pieza',N'MXN',70.2891,0.0000,16.0000,N'30111903',3.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1827')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1827',N'1827',N'',N'MATERIAL',N'',N'ESCOBA',N'Pieza',N'MXN',34.4800,0.0000,16.0000,N'47131604',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'726')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'726',N'ESCFINJS_10',N'',N'ESCOMBRO',N'',N'ESCOMBRO FINO JASPEADO SACO',N'Pieza',N'MXN',5.8678,0.0000,16.0000,N'11111502',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'729')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'729',N'HAMAESEC_22',N'',N'ESE',N'',N'ESE PARA HAMACA CHICA',N'Pieza',N'MXN',6.6543,0.0000,16.0000,N'31132100',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'730')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'730',N'HAMAESEG_22',N'',N'ESE',N'',N'ESE PARA HAMACA GRANDE',N'Pieza',N'MXN',7.0000,0.0000,16.0000,N'31132100',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'392')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'392',N'EA31410',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR ALUMINIO 1 LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'393')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'393',N'EA31402',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR ALUMINIO 250 ML.',N'Pieza',N'MXN',43.0800,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'374')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'374',N'EA31440',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR ALUMINIO 4LT.',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'396')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'396',N'EA31405',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR ALUMINIO 500 ML.',N'Pieza',N'MXN',68.9600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'377')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'377',N'EA30610',N'',N'Esmaltes',N'',N'ESMALTE LINEA 300 COLOR AMARILLO CROMO 1LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'398')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'398',N'EA30602',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO CROMO 250 ML.',N'Pieza',N'MXN',43.0800,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'399')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'399',N'EA30640',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO CROMO 4 LT',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'400')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'400',N'EA30605',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO CROMO 500 ML',N'Pieza',N'MXN',68.9600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'401')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'401',N'EA31210',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO LIMON 1 LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'402')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'402',N'EA31202',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO LIMON 250 ML',N'Pieza',N'MXN',43.0800,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'403')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'403',N'EA31240',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO LIMON 4 LT',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'404')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'404',N'EA31205',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO LIMON 500 ML.',N'Pieza',N'MXN',68.9600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'390')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'390',N'EA31510',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO OCRE 1 LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'406')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'406',N'EA31502',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO OCRE 250 ML',N'Pieza',N'MXN',43.0800,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'407')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'407',N'EA31540',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO OCRE 4 LT',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'408')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'408',N'EA31505',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AMARILLO OCRE 500 ML.',N'Pieza',N'MXN',68.9600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'409')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'409',N'EA34010',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL ACUARIO 1 LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'410')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'410',N'EA34002',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL ACUARIO 250 ML',N'Pieza',N'MXN',43.0800,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'411')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'411',N'EA34040',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL ACUARIO 4 LT',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'412')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'412',N'EA34005',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL ACUARIO 500 ML',N'Pieza',N'MXN',68.9600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'375')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'375',N'EA30310',N'',N'Esmaltes',N'',N'ESMALTE LINEA 300 COLOR AZUL FUERTE 1LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'388')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'388',N'EA35010',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL INTENSO 1 LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'414')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'414',N'EA35002',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL INTENSO 250 ML.',N'Pieza',N'MXN',43.0800,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'415')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'415',N'EA35040',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL INTENSO 4 LT.',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'416')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'416',N'EA35005',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR AZUL INTENSO 500 ML.',N'Pieza',N'MXN',68.9600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'380')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'380',N'EA30010',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR BLANCO 1 LT',N'Pieza',N'MXN',125.2200,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'426')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'426',N'EA30090',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR BLANCO 19 LT.',N'Pieza',N'MXN',1977.0500,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'428')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'428',N'EA30040',N'',N'Esmaltes',N'',N'ESMALTE LÍNEA 300 COLOR BLANCO 4 LT.',N'Pieza',N'MXN',450.1600,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'468')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'468',N'EB60010',N'',N'Esmaltes',N'',N'ESMALTE LINEA BRIL FAST COLOR BLANCO 1 LT.',N'Pieza',N'MXN',117.6000,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'470')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'470',N'EB60040',N'',N'Esmaltes',N'',N'ESMALTE LINEA BRIL FAST COLOR BLANCO 4 LT.',N'Pieza',N'MXN',432.4300,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1820')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1820',N'ESMBRIL_4NEG',N'',N'Esmaltes',N'SIN MARCA',N'ESMALTE LINEA BRIL FAST NEGRO 4 LT.',N'Pieza',N'MXN',848.2500,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1358')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1358',N'EA34111',N'',N'Esmaltes',N'',N'ESMALTE LINEA TECNOBRILL NEGRO MATE 19L',N'Pieza',N'MXN',1633.5000,0.0000,16.0000,N'31211501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1636')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1636',N'1636',N'',N'LOSAMAT',N'',N'ESMALTE NEGRO MATE GALON',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'73181104',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1586')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1586',N'ESPLEDT70',N'',N'LOSAMAT',N'',N'ESPEJO LED TOUCH DE 70 X 50',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'56101545',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1311')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1311',N'NIV_CAMINO',N'',N'LOSAMAT',N'',N'ESTIMACION 1 NIVELACIÓN DE CAMINOS EN EL MUNICIPIO DE CACALCHÉN BENEFICIANDO AL PROGRAMA SEMBRANDO VIDA, EN EL MUNICIPIO DE CACALCHÉN, YUCATÁN',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'81101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1313')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1313',N'1313',N'',N'LOSAMAT',N'',N'ESTIMACION 3 NIVELACIÓN DE CAMINOS EN EL MUNICIPIO DE CACALCHÉN BENEFICIANDO AL PROGRAMA SEMBRANDO VIDA, EN EL MUNICIPIO DE CACALCHÉN, YUCATÁN',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'81101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1637')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1637',N'1637',N'',N'LOSAMAT',N'',N'ESTOPA ESTANDAR',N'Pieza',N'MXN',62.5000,0.0000,16.0000,N'11162116',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1821')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1821',N'ESTFINB_500',N'',N'Ferretería',N'SIN MARCA',N'ESTOPA FINA EXTRA BLANCA DE PRIMERA 500 GRS',N'Pieza',N'MXN',38.7500,0.0000,16.0000,N'11162116',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1608')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1608',N'EXCAV_HIDRA',N'',N'LOSAMAT',N'',N'EXCAVADORA HIDRAULICA LOTE NO. 150 2020 CAT 323D3 S/N CAT032DPFEY01359 FECHA DE PEDIMENTO:20/06/2022 EN ESTADO EN QUE SE ENCUENTRA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'22101526',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1307')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1307',N'REC_LIMPIEZA',N'',N'LOSAMAT',N'',N'FACTURA REFERENTE A ORDEN DE SERVICIO OS0073 POR RECONSTRUCCIÓN, LIMPIEZA, AFINE Y COMPACTACIÓN DE LA BASE DE SASHCAB EXISTENTE, EN MAL ESTADO SIN APORTACIÓN DE MATERIAL DE BANCO, EXTENDIDO Y NIVELADO POR MEDIOS MANUALES, HUMEDECIDO Y COMPACTACIÓN',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'733')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'733',N'MANI12_52',N'',N'FALSA',N'SIN MARCA',N'FALSA MANIOBRA',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'731')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'731',N'MANI10_52',N'',N'FALSA',N'SIN MARCA',N'FALSA MANIOBRA 6T',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'732')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'732',N'MANI11_52',N'',N'FALSA',N'',N'FALSA MANIOBRA DE 1.5 TONELADAS',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1818')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1818',N'FELP009_25POL',N'',N'Ferretería',N'SIN MARCA',N'FELPA PRO No. 9 DE 25MM POLIESTER',N'Pieza',N'MXN',21.1800,0.0000,16.0000,N'31211906',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'735')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'735',N'FIBRAMIX6_09',N'',N'FIBRAMIX',N'',N'FIBRAMIX 600 GR',N'Pieza',N'MXN',56.3967,0.0000,16.0000,N'30111901',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'736')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'736',N'FISEDF_BLC',N'',N'ACERO',N'',N'FILO DE SEGUETA BLANCO REFORZADO',N'Pieza',N'MXN',16.3781,0.0000,16.0000,N'27111552',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'737')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'737',N'FISEDF_00',N'',N'ACERO',N'',N'FILO DE SEGUETA DIENTE FINO',N'Pieza',N'MXN',11.2100,0.0000,16.0000,N'27111552',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1424')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1424',N'FLETE_3TONS',N'',N'BLOCK',N'',N'FLETE MAYOR 3 TONS UMAN',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'78121601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'742')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'742',N'FLOT_52',N'',N'FLOTIN',N'',N'FLOTIN HULE ESPUMA',N'Pieza',N'MXN',25.9881,0.0000,16.0000,N'27111917',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'743')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'743',N'GONDOLAESCFINO 2-0',N'',N'GONDOLA',N'',N'GONDOLA DE ESCOMBRO FINO (30 METROS)',N'Pieza',N'MXN',4200.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'744')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'744',N'GONDOLAGRAVA30M',N'',N'GONDOLA',N'',N'GONDOLA DE GRAVA',N'Pieza',N'MXN',6600.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1723')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1723',N'GONDOLAGRAVILLA30',N'',N'GONDOLA',N'',N'GONDOLA DE GRAVILLA',N'Pieza',N'MXN',12500.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'745')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'745',N'GONDOLAPOLVO30M',N'',N'GONDOLA',N'',N'GONDOLA POLVO DE PIEDRA',N'Pieza',N'MXN',6600.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'747')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'747',N'GRAVA_10',N'',N'GRAVA',N'',N'GRAVA DE PIEDRA 3/4 SACO',N'Pieza',N'MXN',16.5701,0.0000,16.0000,N'11111611',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1088')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1088',N'GRAVILLA_ 30 M3',N'',N'MATERIAL',N'',N'GRAVILLA 1/4 (30 M3)',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111611',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'749')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'749',N'GRAVI_10',N'',N'GRAVILLA',N'',N'GRAVILLA DE PIEDRA SACO',N'Pieza',N'MXN',11.4695,0.0000,16.0000,N'11111611',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1221')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1221',N'1221',N'',N'SIN CLASIFICAR',N'',N'GRAVON 4 A 0 (30 M3)',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111611',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1554')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1554',N'Grua_hidrau',N'',N'LOSAMAT',N'',N'Grúa hidráulica sobre camión USADA, Marca XCMG, Modelo GSQZ430, año 2024. Numero de Serie SQZ430A240001. PEDIMENTO: 241637374005470',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'24101624',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1404')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1404',N'CABO_GUARDA',N'',N'LOSAMAT',N'',N'GUARDACABO G2',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39122100',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'754')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'754',N'HAMAB15_22',N'',N'ACERO',N'',N'HAMAQUERO PARA BLOCK DE 12',N'Pieza',N'MXN',15.1366,0.0000,16.0000,N'31132100',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'755')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'755',N'HAMAB20_22',N'',N'ACERO',N'',N'HAMAQUERO PARA BLOCK DE 15',N'Pieza',N'MXN',19.5000,0.0000,16.0000,N'31132100',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'756')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'756',N'HAMARET_22',N'',N'ACERO',N'',N'HAMAQUERO REDONDO CON TAPA',N'Pieza',N'MXN',33.9688,0.0000,16.0000,N'31132100',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1271')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1271',N'HSS:',N'',N'LOSAMAT',N'',N'HSS DE 6*6 DE 31/16 A 12.20 MTS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1484')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1484',N'TENSOR_HIDRA',N'',N'LOSAMAT',N'',N'HYDRAULIC RAIL TENSOR -YLS-9001/TENSOR HIDRÁULICO DE RIELES - YLS 9001          PEDIMENTO 24 16 3737 4005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'23153000',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1546')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1546',N'1546',N'',N'LOSAMAT',N'',N'HYDRAULIC RAIL TENSOR –
YLS- 9001/Tensor hidráulico
de rieles – YLS- 9001 PEDIMENTO 4012673-1640',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'72141700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1735')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1735',N'1735',N'',N'IMPERMEABILIZANTE',N'IMPAC',N'IMPAC BOND HL CUBETA 19 LTS',N'Pieza',N'MXN',927.2900,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'764')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'764',N'IMPFIB300019_09',N'',N'IMPERMEABILIZANTE',N'IMPAC',N'IMPAC EMULSION ASFALTICA FIBRATADA 19 LT',N'Pieza',N'MXN',625.8771,0.0000,16.0000,N'12164900',19.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'767')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'767',N'IMPAGRO30_09',N'',N'IMPERMEABILIZANTE',N'IMPAC',N'IMPAC GROUT PRO SACO 25 KG',N'Pieza',N'MXN',343.1900,0.0000,16.0000,N'12164900',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'772')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'772',N'IMPMDR_110',N'',N'IMPERMEABILIZANTE',N'IMPAC',N'IMPAC MALLA DOBLE REFORZADA 110 M2',N'Pieza',N'MXN',1053.2198,0.0000,16.0000,N'12164900',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1686')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1686',N'IM75090',N'',N'Impermiabilizantes',N'',N'IMPER ACRITERM 3 AÑOS FIBRATADO BLANCO CUBETA 19 LT',N'Pieza',N'MXN',702.0000,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'537')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'537',N'IM77290',N'',N'Impermiabilizantes',N'',N'IMPER ACRITERM CONSTRUPRO 5 AÑOS BLANCO CUBETA 19 LT.',N'Pieza',N'MXN',752.9187,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1705')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1705',N'1705',N'',N'IMPERMEABILIZANTE',N'',N'IMPER ACRITERM FIBRATADO 5 AÑOS BLANCO 19 LT',N'Pieza',N'MXN',1220.0000,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'784')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'784',N'IMPERCSELLADOR_750',N'',N'IMPERMEABILIZANTE',N'IMPERCAUCHO',N'IMPERCAUCHO SELLADOR ACRILICO EXTRA CONCENTRADO 750ML',N'Pieza',N'MXN',99.1400,0.0000,16.0000,N'12164900',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1717')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1717',N'1717',N'',N'IMPERMEABILIZANTE',N'PAYNTER',N'IMPERMEABILIZANTE  PAYNTER BLANCO 5 AÑOS 19 L',N'Pieza',N'MXN',589.6552,0.0000,16.0000,N'12164905',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1716')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1716',N'1716',N'',N'IMPERMEABILIZANTE',N'PAYNTER',N'IMPERMEABILIZANTE  PAYNTER BLANCO 5 AÑOS 4 L',N'Pieza',N'MXN',152.5862,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1819')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1819',N'IMPER10_19',N'',N'Impermiabilizantes',N'SIN MARCA',N'IMPERMEABILIZANTE ACRITERM AISLANTE 10 AÑOS BLANCO CUBETA 19 LT.',N'Pieza',N'MXN',2282.1400,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'787')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'787',N'INGENICRETO_1',N'',N'SELLADOR',N'INGENICRETO',N'INGENICRETO 1KILO',N'Pieza',N'MXN',31.5608,0.0000,16.0000,N'12164900',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1577')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1577',N'INDCOM_001',N'',N'LOSAMAT',N'',N'INODORO COMPLETO TAZA Y CAJA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30181506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1432')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1432',N'IPR10*4',N'',N'LOSAMAT',N'',N'IPR 10''''X4''''(17.9KG/M)A36/''''50/A992A 12.20',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30101704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1429')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1429',N'IPR 10',N'',N'LOSAMAT',N'',N'IPR 10''''X53/4'''' (44.7KG/MA36/50/A992 A 12',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30101704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1433')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1433',N'1433',N'',N'LOSAMAT',N'',N'IPR 14X''''X8''''(64.0KG/M)A36/''''50/992 12.20M',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30101704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1777')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1777',N'1777',N'',N'ROLLO',N'',N'KIMIAKRIL BRILLOSO 4LT',N'Galón',N'MXN',831.8200,0.0000,16.0000,N'31211704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1773')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1773',N'411423',N'',N'ROLLO',N'KIMICOLOR',N'KIMIGUARD CUB 19L',N'Pieza',N'MXN',3336.3233,0.0000,16.0000,N'12164905',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1066')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1066',N'KIMICONCRAPAR_20K',N'',N'PASTA',N'',N'KIMIPLASTER CONCRETO APARENTE 20 KG',N'Pieza',N'MXN',245.0184,0.0000,16.0000,N'31211600',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1298')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1298',N'KIMIPLAMORTCEM_20',N'',N'CEMENTO',N'',N'KIMIPLASTER MORTERO CEMENTOSO 20 KG ACABADO CHUKUM',N'Pieza',N'MXN',344.0000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1780')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1780',N'1780',N'',N'BLOCK',N'',N'LADRILLO DOBLE VENTANA (6X12X24 CM)',N'Pieza',N'MXN',12.0000,0.0000,16.0000,N'30131607',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1778')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1778',N'1778',N'',N'BLOCK',N'',N'LADRILLO GIGANTE DOBLE VENTANA (12X12X24 CM)',N'Pieza',N'MXN',14.1200,0.0000,16.0000,N'30131607',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1779')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1779',N'1779',N'',N'BLOCK',N'',N'LADRILLO GIGANTE PANAL DE ABEJA (12X12X24 CM)',N'Pieza',N'MXN',14.1200,0.0000,16.0000,N'30131607',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1781')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1781',N'1781',N'',N'BLOCK',N'',N'LADRILLO PANAL DE ABEJA (6X12X24 CM)',N'Pieza',N'MXN',12.0000,0.0000,16.0000,N'30131607',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'788')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'788',N'LAMCAR_00',N'',N'LAMINA',N'',N'LAMINA DE CARTÓN (FARDO)',N'Pieza',N'MXN',318.9736,0.0000,16.0000,N'24113002',40.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1668')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1668',N'1668',N'',N'LOSAMAT',N'',N'LAMINA LISA GALVANIZADA C 26 3*10',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102004',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1659')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1659',N'LAMPLAS_1.5',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 1.50',N'Pieza',N'MXN',240.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1660')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1660',N'LAMPLAS_2.20',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 2.20',N'Pieza',N'MXN',352.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1652')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1652',N'LAMPLAS_2.5',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 2.50',N'Pieza',N'MXN',400.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1653')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1653',N'LAMPLAS_3.05',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 3.05',N'Pieza',N'MXN',488.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1661')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1661',N'LAMPLAS_3.60',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 3.60',N'Pieza',N'MXN',576.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1654')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1654',N'LAMPLAS_4.20',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 4.20',N'Pieza',N'MXN',672.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1741')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1741',N'LAMPLAS_4.60',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 4.60',N'Pieza',N'MXN',736.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1655')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1655',N'LAMPLAS_5.00',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 5.00',N'Pieza',N'MXN',800.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1742')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1742',N'LAMPLAS_5.50',N'',N'LAMINA',N'SIN MARCA',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 5.50',N'Pieza',N'MXN',1660.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1656')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1656',N'LAMPLAS_6.10',N'',N'LAMINA',N'',N'LAMINA PLASTITEJA MODELO PRAGA  1 X 6.10',N'Pieza',N'MXN',976.0000,0.0000,16.0000,N'30265802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1272')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1272',N'LAM_RN',N'',N'LOSAMAT',N'',N'LAMINA RN-100 Z. ALUM C26 A 7.32',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102004',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1575')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1575',N'LAV_001',N'',N'LOSAMAT',N'',N'LAVABO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30181504',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'795')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'795',N'LAV_CHIGRA',N'',N'LAVADERO',N'',N'LAVADERO GRANITO CHICO',N'Pieza',N'MXN',359.9927,0.0000,16.0000,N'52141611',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'796')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'796',N'LAV_GRAGRAN',N'',N'LAVADERO',N'',N'LAVADERO GRANITO GRANDE',N'Pieza',N'MXN',579.8865,0.0000,16.0000,N'52141611',17.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'797')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'797',N'LAVGRAN_MED',N'',N'LAVADERO',N'',N'LAVADERO GRANITO MEDIANO',N'Pieza',N'MXN',529.9939,0.0000,16.0000,N'52141611',15.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1583')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1583',N'LLAVMON_001',N'',N'LOSAMAT',N'',N'LLAVE DE MONOMANDO EXPORA CROMO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30181700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1496')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1496',N'LLAV_RIELES',N'',N'LOSAMAT',N'',N'LLAVE UNIVERSAL PARA RIELES, FABRICANTE LIAONING PUBLIC WORKS RAILWAY EQUIPMENT MANUFACTURING CO., LTD. MODELO NLB-600 MOTOR DIESEL HONDA. NÚMERO DE SERIE SHK* JH168F GCAWH-1532081. PEDIMENTO 241637374005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1497')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1497',N'LLAVE_RIELESH',N'',N'LOSAMAT',N'',N'LLAVE UNIVERSAL PARA RIELES, FABRICANTE LIAONING PUBLIC WORKS RAILWAY EQUIPMENT MANUFACTURING CO., LTD. MODELO NLB-600 MOTOR DIESEL HONDA. NÚMERO DE SERIE SHK* JH168F GCAWH-1968473. PEDIMENTO 241637374005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'800')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'800',N'LONA_01',N'',N'LONA',N'',N'LONA',N'Pieza',N'MXN',5696.8288,0.0000,16.0000,N'31261601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1785')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1785',N'1785',N'',N'LONA',N'',N'LONA REFORZADA INDUSTRIAL 6 X 6 M',N'Pieza',N'MXN',2858.2800,0.0000,16.0000,N'31261601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1494')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1494',N'CERAMICO_20X30',N'',N'PISO',N'',N'LOSETA RECUBRIMIENTO CERAMICO 20 X 30',N'Pieza',N'MXN',172.6666,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1574')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1574',N'PISCERBEI_30',N'',N'LOSAMAT',N'',N'M2 DE PISO CERAMICO 30 X 30 COLOR BEIGE',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1573')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1573',N'PISCERBCO_30',N'',N'LOSAMAT',N'',N'M2 DE PISO CERAMICO 30 X 30 COLOR BLANCO',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1572')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1572',N'PISCERBEI_33',N'',N'LOSAMAT',N'',N'M2 DE PISO CERAMICO 33 X 33 COLOR BEIGE',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1571')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1571',N'PISCERBCO_33',N'',N'LOSAMAT',N'',N'M2 DE PISO CERAMICO 33 X 33 COLOR BLANCO',N'metro cuadrado',N'MXN',254.8649,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1791')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1791',N'PISCER_43',N'',N'LOSAMAT',N'SIN MARCA',N'M2 PISO CERAMICO 43X43',N'metro cuadrado',N'MXN',274.8017,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1505')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1505',N'1505',N'',N'LOSAMAT',N'',N'M2 Suministro y colocación de pisos en Oxxo monarca. Incluye:  materiales',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1064')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1064',N'MALELE661010_00',N'',N'ACERO',N'',N'MALLA ELECT 6-6-10-10 ML',N'Pieza',N'MXN',47.2017,0.0000,16.0000,N'30111903',2.5000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'806')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'806',N'MALELE661010R_00',N'',N'ACERO',N'',N'MALLA ELECTROSOLDADA 6-6-10-10 ROLLO',N'Pieza',N'MXN',1888.0684,0.0000,16.0000,N'30111903',100.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'809')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'809',N'MALPLABV130_02',N'',N'MALLA RAFIA',N'',N'MALLA PLAFONERA REFORZADA  ROLLO DE 1X50 MTS BARI',N'Pieza',N'MXN',652.9600,0.0000,16.0000,N'11162108',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'810')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'810',N'MALPLABV100_02',N'',N'MALLA RAFIA',N'',N'MALLA PLAFONERA ROLLO DE 1X50 MTS BARI',N'Pieza',N'MXN',470.6300,0.0000,16.0000,N'11162108',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1776')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1776',N'1776',N'',N'ROLLO',N'',N'MALLA RETRICULADA DE FIBRA 1 MT X 50 MT 130 GRS',N'ROLLO',N'MXN',848.5000,0.0000,16.0000,N'30103204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1787')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1787',N'1787',N'',N'MATERIAL',N'',N'MALLASOMBRA',N'Pieza',N'MXN',1128.0418,0.0000,16.0000,N'11162111',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1487')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1487',N'MANGUERA_NEGRA',N'',N'LOSAMAT',N'',N'MANGUERA NEGRA DE 1'''' CEDULA 40',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40142000',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'811')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'811',N'MANI06_52',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA CENTRO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1324')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1324',N'MANIO1_COUNTRY1',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA COUNTRY CLUB',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'812')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'812',N'MANI13_52',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA DE 20 TONELADAS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1482')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1482',N'MAN_ENT',N'',N'LOSAMAT',N'',N'MANIOBRA ENTREGA',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'78121601',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'813')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'813',N'MANI02_52',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA EXPRESS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1310')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1310',N'mani_foranea_2',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA FORANEA 2',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'814')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'814',N'MANI03_52',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA FORANEO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1058')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1058',N'MANI04_52',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA LOCAL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1059')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1059',N'MANI05_52',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA NOCTURNA',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1538')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1538',N'MAN_TRASL',N'',N'LOSAMAT',N'',N'MANIOBRA TRASLADO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1615')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1615',N'1615',N'',N'MANIOBRA RAFIA',N'',N'MANIOBRA ZONA CAUCEL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1519')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1519',N'MANT_ SERV_MAY',N'',N'LOSAMAT',N'',N'MANTENIMIENTO SERVICIO MAYOR DE MAQUINA AMOLADORA DE PERFIL DE RIEL – NGM- 6.0',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72151802',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1520')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1520',N'MANT_SERV_LLAV',N'',N'LOSAMAT',N'',N'MANTENIMIENTO SERVICIO MAYOR DE MAQUINA LLAVE DE IMPACTO PORTÁTIL – NLB-500',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72151802',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1584')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1584',N'1584',N'',N'LOSAMAT',N'',N'MANTENIMIENTO Y REPARACION TIRAFONDEADORA,CAMBIO DE SISTEMA,INCLUYE PISTON, LUBRICACIÓN DE SERVICIO Y MANTENIMIENTO MAYOR, INCLUYE PIEZAS Y REFACCIONES NECESARIAS, ACEITE Y MANO DE OBRA',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'78181500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1729')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1729',N'1729',N'',N'Productos varios',N'',N'MARRO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1727')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1727',N'1727',N'',N'Productos varios',N'',N'MARTILLO',N'Pieza',N'MXN',0.8000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'817')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'817',N'MAASGIN20A_EMBOL',N'',N'MASILLA',N'',N'MASILLA 20 KG EMBOLSADO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31201605',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1702')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1702',N'31201605',N'',N'MASILLA',N'PERDURA',N'MASILLA BLANCA PERDURA 25 KG',N'Pieza',N'MXN',178.4483,0.0000,16.0000,N'31201605',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1536')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1536',N'CEMIX_MASILLA25',N'',N'MASILLA',N'CEMIX',N'MASILLA CEMIX DE 25KG',N'Saco',N'MXN',84.4828,0.0000,16.0000,N'31201605',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1295')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1295',N'MASIFINAGRIS_20',N'',N'MASILLA',N'',N'MASILLA FINA GRIS 20 KG',N'Pieza',N'MXN',51.2700,0.0000,16.0000,N'31201605',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1296')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1296',N'MASIFINAGRIS_40',N'',N'MASILLA',N'',N'MASILLA FINA GRIS 40 KG',N'Pieza',N'MXN',93.4007,0.0000,16.0000,N'31201605',40.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1747')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1747',N'OUTLET01',N'',N'MASILLA',N'',N'MASILLA FINA GRIS 40 KG OUTLET',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1297')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1297',N'MASIFINAFIBRA_40',N'',N'MASILLA',N'',N'MASILLA FINA GRIS CON FIBRA 40 KG',N'Pieza',N'MXN',93.4002,0.0000,16.0000,N'31201625',40.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1748')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1748',N'OUTLET02',N'',N'MASILLA',N'',N'MASILLA FINA GRIS CON FIBRA 40 KG OUTLET',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1426')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1426',N'MASI_BEXBCO40',N'MASILLA_MAYAXEL-40',N'MASILLA',N'',N'MASILLA MAYAXEL BEXEL BLANCO REGIONAL 20 KG',N'Pieza',N'MXN',146.5517,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1550')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1550',N'MASI_BEXGRIS20',N'',N'MASILLA',N'',N'MASILLA MAYAXEL BEXEL GRIS 20KG',N'Saco',N'MXN',68.0000,0.0000,16.0000,N'31201605',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1495')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1495',N'MASILLA_PERDURA',N'',N'MASILLA',N'',N'MASILLA PERDURA GRIS 25 KG',N'Pieza',N'MXN',81.3300,0.0000,16.0000,N'31201605',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1691')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1691',N'30111504',N'',N'MASILLA',N'PROCON',N'MASILLA PROCON GRIS 25 KG',N'Pieza',N'MXN',55.6740,0.0000,16.0000,N'31201605',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1692')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1692',N'301115044',N'',N'MASILLA',N'',N'MASILLA PROCON GRIS C/FIBRA 25 KG',N'Pieza',N'MXN',60.5742,0.0000,16.0000,N'31201605',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'833')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'833',N'MASTERL110D_09',N'',N'MASTERLIFE',N'',N'MASTERLIFE 110 D BASF GRAL',N'Pieza',N'MXN',738.1600,0.0000,16.0000,N'12164900',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'837')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'837',N'BASEM3_11',N'',N'MATERIAL',N'',N'MATERIAL BASE DE 2 A 0',N'Pieza',N'MXN',1462.8000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1465')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1465',N'MAT_REL',N'',N'LOSAMAT',N'',N'MATERIAL DE RELLENO EN OBRAS PIEDRA DE AGUA, GRAN CALZADA Y AMAVITA',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'838')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'838',N'PIEHI_10',N'',N'MATERIAL',N'',N'MATERIAL PARA CIMENTACIÓN',N'Pieza',N'MXN',2.0002,0.0000,16.0000,N'11111608',40.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1355')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1355',N'1355',N'',N'LOSAMAT',N'',N'MATERIAL PARA RELLENO',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1078')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1078',N'MAT_GREÑA',N'',N'MATERIAL',N'',N'MATERIAL PARA RELLENO GREÑA (30 m3)',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111608',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1130')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1130',N'MEMBIMPSENACU',N'',N'IMPERMEABILIZANTE',N'',N'MEMBRANA IMPERMEABILIZANTE SENCILLA ACUARIO',N'Pieza',N'MXN',403.9453,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1453')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1453',N'1453',N'',N'LOSAMAT',N'',N'MONTACARGAS CON MOTOR A DIESEL EQUIPADO CON MASTIL 5 METROS. EN EL ESTADO QUE SE ENCUENTRA. MARCA: HELI. 
MODELO: CPCD35. 
NÚMERO DE SERIE: 010353F5862
PEDIMENTO: 24 16 3737 4005561',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'24101602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1555')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1555',N'MON_CARG',N'',N'LOSAMAT',N'',N'MONTACARGAS CON MOTOR A DIESEL EQUIPADO CON MASTIL 5 METROS. EN EL ESTADO QUE SE ENCUENTRA. MARCA: HELI. 
MODELO: CPCD35. 
NÚMERO DE SERIE: 010353F8222
PEDIMENTO: 24 16 3737 4005562',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'24101602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1543')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1543',N'1543',N'',N'LOSAMAT',N'',N'MONTACARGAS MARCA HELI AÑO 2024
CAPACIDAD 3.5 TONELADAS  DIESEL CPCD35  TRANSMISION MANUAL MOTOR QUANCHAI PEDIMENTO 241637374005561',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'24101602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1288')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1288',N'POL_MONT',N'',N'LOSAMAT',N'',N'MONTEN 3* X 1 1/2 6M',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1824')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1824',N'1824',N'',N'MATERIAL',N'',N'MONTEN GALVANIZADO DE 3'''' CAL-14 A 6 MTS',N'Pieza',N'MXN',537.0792,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1270')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1270',N'MON_ZINTRO',N'',N'LOSAMAT',N'',N'MONTEN ZINTRO GALV C-14 6*6 MTS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30103600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1529')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1529',N'MORTERO_25',N'',N'CEMENTOS',N'',N'MORTERO 25 KG',N'Pieza',N'MXN',91.7299,0.0000,16.0000,N'30111601',25.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'865')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'865',N'MORT50_16',N'',N'CEMENTO',N'',N'MORTERO 50 KG',N'Pieza',N'MXN',153.8966,0.0000,16.0000,N'30111601',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1379')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1379',N'Mortero_TECNO',N'',N'CEMENTOS',N'TECNO GROUT',N'Mortero TECNO GROUT 25 KG',N'Pieza',N'MXN',261.1250,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1440')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1440',N'MAPEI _SACO _20 KG',N'',N'YESO',N'',N'MORTEX BASECOAT GRIS FINO, MAPEI SACO 20 KG (BULTO)',N'Pieza',N'MXN',310.8900,0.0000,16.0000,N'30111504',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1522')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1522',N'PANEL_PERMA-BASE',N'',N'YESO',N'',N'PANEL DE CEMENTO PERMA BASE',N'Pieza',N'MXN',727.6900,0.0000,16.0000,N'12162302',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1434')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1434',N'PANEL_ESTANDAR DE 1.22 X 2.44 12.7 MM',N'',N'YESO',N'',N'PANEL DE YESO LIGHT ESTANDAR DE 1.22 X 2.44 12.7 MM',N'Pieza',N'MXN',210.0825,0.0000,16.0000,N'30161509',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1435')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1435',N'ESO RESISTENTE_1.22 X 2.44 12.7 MM',N'',N'YESO',N'',N'PANEL DE YESO RESISTENTE A HUMEDAD DE 1.22 X 2.44 12.7 MM',N'Pieza',N'MXN',295.3000,0.0000,16.0000,N'30161509',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1436')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1436',N'YESO _RESISTENTE A_ MOHO',N'',N'YESO',N'',N'PANEL DE YESO RESISTENTE A MOHO DE 1.22 X 2.44 12.7 MM',N'Pieza',N'MXN',220.5389,0.0000,16.0000,N'30161509',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1770')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1770',N'1770',N'',N'YESO',N'',N'PANEL W REFORZADO 3 PULGADAS PZA',N'Pieza',N'MXN',824.0000,0.0000,16.0000,N'30161505',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1594')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1594',N'1594',N'',N'LOSAMAT',N'',N'PAÑO 1.22 X 3.66 6 M',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102015',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'872')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'872',N'MUROMEBC20_01',N'',N'PASTA',N'',N'PASTA BARIMEX BLANCO 20 KG',N'Pieza',N'MXN',149.3700,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1421')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1421',N'CHUK_AMARILLO',N'',N'CHUKUM',N'',N'PASTA CHUKUM 20 KG COLOR AMARILLO',N'Pieza',N'MXN',199.0000,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1422')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1422',N'CHUK_AZUL',N'',N'CHUKUM',N'',N'PASTA CHUKUM 20 KG COLOR AZUL',N'Pieza',N'MXN',199.0000,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1423')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1423',N'CHUK_VERDE',N'',N'CHUKUM',N'',N'PASTA CHUKUM 20 KG COLOR VERDE',N'Pieza',N'MXN',199.0000,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'868')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'868',N'PASTACHUK_20',N'',N'PASTA',N'',N'PASTA CHUKUM 20 KILOS',N'Pieza',N'MXN',155.6286,0.0000,16.0000,N'31211600',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1813')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1813',N'1813',N'',N'PASTA',N'PEGASO',N'PASTA CHUKUM PEGASO 20 KG',N'Pieza',N'MXN',216.3793,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'869')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'869',N'PASEXTRAB_08',N'',N'PASTA',N'',N'PASTA EXTRA FINA BLANCA EY',N'Pieza',N'MXN',174.1000,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1842')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1842',N'1842',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR AMARILLO IZAMAL 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1858')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1858',N'1858',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR BEIGE CREMA 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1859')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1859',N'1859',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR BEIGE OBLEA 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1831')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1831',N'1831',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR BLANCO REGIONAL 20 KG',N'Pieza',N'MXN',105.0000,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1837')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1837',N'1837',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR BLANCO SASCAB 20 KG',N'Pieza',N'MXN',227.6800,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1854')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1854',N'1854',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CAFÉ AVELLANA 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1853')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1853',N'1853',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CAFÉ CACAO 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1855')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1855',N'1855',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CAFÉ MOTUL 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1840')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1840',N'1840',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CAFÉ REGIONAL 20 KG',N'Pieza',N'MXN',227.6800,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1836')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1836',N'1836',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CHUKUM 20 KG',N'Pieza',N'MXN',227.6800,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1845')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1845',N'1845',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CHUKUM MAYAB 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1833')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1833',N'1833',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR CONCRETO APARENTE 20 KG',N'Pieza',N'MXN',204.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1832')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1832',N'1832',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR GRIS 20 KG',N'Pieza',N'MXN',78.1400,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1839')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1839',N'1839',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR GRIS CLARO 20 KG',N'Pieza',N'MXN',227.6800,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1850')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1850',N'1850',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR GRIS MAYAB 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1834')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1834',N'1834',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR GRIS OBSCURO 20 KG',N'Pieza',N'MXN',204.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1848')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1848',N'1848',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR LAJA MAYAB 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1838')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1838',N'1838',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR LAJA NATURAL 20 KG',N'Pieza',N'MXN',227.6800,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1857')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1857',N'1857',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NARANJA HALACHO 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1849')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1849',N'1849',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NARANJA MAYAB 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1843')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1843',N'1843',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NARANJA SOLSTICIO 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1852')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1852',N'1852',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NARANJA TEMOZON 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1856')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1856',N'1856',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NEGRO KIMBILA 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1844')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1844',N'1844',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NEGRO MAYAB 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1847')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1847',N'1847',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR NEGRO OBSIDIANA 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1835')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1835',N'1835',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR ROJO HACIENDA 20 KG',N'Pieza',N'MXN',204.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1860')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1860',N'1860',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR ROJO OXIDO 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1846')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1846',N'1846',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR ROSA HACIENDA 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1841')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1841',N'1841',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR VERDE ESMERALDA 20 KG',N'Pieza',N'MXN',253.4500,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1851')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1851',N'1851',N'',N'MASILLA',N'',N'PASTA FINA MARCA DURAPLAST COLOR VERDE MAYAB 20 KG',N'Pieza',N'MXN',216.6600,0.0000,16.0000,N'30151900',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1425')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1425',N'Pasta_cemix-20k',N'',N'PASTA',N'CEMIX',N'PASTA FINA PLUS CEMIX 20 KG',N'Pieza',N'MXN',208.6134,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'873')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'873',N'MUROMEGR20_02',N'',N'PASTA',N'',N'PASTA MUROMEX GRIS 20 KG',N'Pieza',N'MXN',88.5730,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1806')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1806',N'1806',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO  AMANECER MAYA (NARANJA) 20 KG',N'Pieza',N'MXN',198.2759,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1807')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1807',N'1807',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO CHAKA MAYA (OCRE) 20 KG',N'Pieza',N'MXN',198.2759,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1809')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1809',N'1809',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO FLAMINGO MAYA (ROSA) 20 KG',N'Pieza',N'MXN',224.1379,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1808')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1808',N'1808',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO FLANBOYAN MAYA (ADOBE) 20 KG',N'Pieza',N'MXN',204.4800,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1814')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1814',N'1814',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO HACIENDA GRIS (GRIS) 20 KG',N'Pieza',N'MXN',162.9310,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1810')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1810',N'1810',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO INFINITO MAYA (AZUL) 20 KG',N'Pieza',N'MXN',437.2400,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1811')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1811',N'1811',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO JADE MAYA (VERDE) 20 KG',N'Pieza',N'MXN',431.0345,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1812')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1812',N'1812',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO ORO MAYA (AMARILLO) 20 KG',N'Pieza',N'MXN',245.6897,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1815')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1815',N'1815',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO RAIZ MAYA (CAFE) 20 KG',N'Pieza',N'MXN',204.4800,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1816')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1816',N'1816',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO SOMBRA MAYA (NEGRO) 20 KG',N'Pieza',N'MXN',431.0344,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1817')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1817',N'1817',N'',N'PASTA',N'PEGASO',N'PASTA PEGASO TIERRA MAYA (ROJO) 20 KG',N'Pieza',N'MXN',224.1379,0.0000,16.0000,N'30111802',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1761')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1761',N'1761',N'',N'ADOCRETO',N'',N'PATIO MARIPOSA 29 X 29 X 7 CM PZA',N'Pieza',N'MXN',84.0000,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1708')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1708',N'PAZTI_BOQUILLA_ADOBE',N'',N'BOQUILLA',N'PAZTI',N'PAZTI BOQUILLA ADOBE SN/A 5KG',N'Pieza',N'MXN',93.1034,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1709')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1709',N'PAZTI_BOQUILLA_ALMENDRA',N'',N'BOQUILLA',N'PAZTI',N'PAZTI BOQUILLA ALMENDRA SN/A 5KG',N'Pieza',N'MXN',103.4481,0.0000,16.0000,N'30111500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1257')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1257',N'PAZTI_BOQUIARCIL5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA ARCILLA SN/A 5KG',N'Pieza',N'MXN',99.6029,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1314')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1314',N'PAZTI_BOQUIBEI_5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA BEIGE SN/A 5KG',N'Pieza',N'MXN',103.0398,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1260')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1260',N'PAZTI_BOQUIBCO5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA BLANCO SN/A 5KG',N'Pieza',N'MXN',103.4334,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1415')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1415',N'PAZTI_BOQUICHOCO_5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA CHOCOLATE SN/A 5KG',N'Pieza',N'MXN',102.8645,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1256')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1256',N'PAZTI_BOQUIGR5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA GRIS SN/ 5KG',N'Pieza',N'MXN',103.3221,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1416')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1416',N'PAZTI_BOQUILADRILLO',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA LADRILLO SN/A 5KG',N'Pieza',N'MXN',86.0334,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1259')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1259',N'PAZTI_BOQUINARF5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA MARFIL SN/A 5KG',N'Pieza',N'MXN',103.4473,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1255')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1255',N'PAZTI_BOQUINEG5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA NEGRO SN/A 5KG',N'Pieza',N'MXN',103.2499,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1477')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1477',N'Pazti_Roble-5k',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA ROBLE SN/A 5KG',N'Pieza',N'MXN',101.5966,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1258')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1258',N'PAZTI_BOQUITERRA5',N'',N'BOQUILLA',N'',N'PAZTI BOQUILLA TERRACOTA SN/A 5KG',N'Pieza',N'MXN',103.0739,0.0000,16.0000,N'31201602',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1245')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1245',N'PAZTI_COLORC1',N'',N'POLVO',N'',N'PAZTI COLOR PARA CEMENTO AMARILLO OXIDO 1KG',N'Pieza',N'MXN',51.6297,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1248')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1248',N'PAZTI_COLORCAZULR',N'',N'POLVO',N'',N'PAZTI COLOR PARA CEMENTO AZUL REY 1KG',N'Pieza',N'MXN',66.3647,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1247')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1247',N'PAZTI_COLORCCAFE',N'',N'POLVO',N'',N'PAZTI COLOR PARA CEMENTO CAFE OBSCURO 1KG',N'Pieza',N'MXN',51.5205,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'371')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'371',N'CA93010',N'',N'Impermiabilizantes',N'PAZTI',N'PAZTI COLOR PARA CEMENTO NEGRO 1KG',N'Pieza',N'MXN',51.7239,0.0000,16.0000,N'31211503',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1246')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1246',N'PAZTI_COLORROJ1',N'',N'POLVO',N'',N'PAZTI COLOR PARA CEMENTO ROJO OXIDO 1KG',N'Pieza',N'MXN',51.7241,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1249')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1249',N'PAZTI_COLORCVERDEES1',N'',N'POLVO',N'',N'PAZTI COLOR PARA CEMENTO VERDE ESMERALDA 1KG',N'Pieza',N'MXN',66.0280,0.0000,16.0000,N'31211600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1253')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1253',N'PAZTI-RESI1K',N'',N'IMPERMEABILIZANTE',N'',N'PAZTI RESINA B-18 1KG',N'Pieza',N'MXN',127.7673,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1698')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1698',N'PAZTI_RES 20L',N'',N'IMPERMEABILIZANTE',N'',N'PAZTI RESINA B-18 CUBETA 20L',N'Pieza',N'MXN',1637.9359,0.0000,16.0000,N'13111008',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1254')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1254',N'PAZTI_RESINRAM1',N'',N'IMPERMEABILIZANTE',N'',N'PAZTI RESINA RAM 1KG',N'Pieza',N'MXN',77.2947,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1250')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1250',N'PAZTI_CRETEBCO1',N'',N'CRETEK',N'',N'PAZTICRETE BLANCO 1KG',N'Pieza',N'MXN',73.1422,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1251')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1251',N'PAZTI_CRETEGRIS1',N'',N'CRETEK',N'',N'PAZTICRETE GRIS 1KG',N'Pieza',N'MXN',67.2911,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1595')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1595',N'1595',N'',N'LOSAMAT',N'',N'PEFIL DE POLICARBONATO TIPO H 6.00',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102306',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'878')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'878',N'PEGBLOC20_10',N'',N'PEGABLOCK',N'',N'PEGABLOCK GRIS 40 KG MAPSA',N'Pieza',N'MXN',102.0100,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'880')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'880',N'PEGABLK_MAYAM40',N'',N'PEGABLOCK',N'',N'PEGABLOCK MAYAMAT 20 KG',N'Pieza',N'MXN',51.2069,0.0000,16.0000,N'31201605',40.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'883')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'883',N'PEGMARMG20_52',N'',N'PEGAMARMOL',N'',N'PEGAMARMOL GRIS 20 KG',N'Pieza',N'MXN',77.3468,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'884')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'884',N'PEGAM1_09',N'',N'PEGAMENTO',N'',N'PEGAMENTO  BLANCO 1 LITRO',N'Pieza',N'MXN',30.2700,0.0000,16.0000,N'31201610',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'885')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'885',N'PEGAM5_09',N'',N'PEGAMENTO',N'',N'PEGAMENTO BLANCO 1/2 LITRO',N'Pieza',N'MXN',15.0000,0.0000,16.0000,N'31201610',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'890')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'890',N'PEGPORCGR20_52',N'',N'PEGAPORCELANATO',N'',N'PEGAPORCELANATO GRIS 20 KG',N'Pieza',N'MXN',93.2155,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1294')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1294',N'PEGAZULBCO_20',N'',N'PEGAZULEJO',N'',N'PEGAZULEJO BLANCO 20 KG',N'Pieza',N'MXN',67.0158,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1795')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1795',N'1795',N'',N'PEGAZULEJO',N'',N'PEGAZULEJO BLANCO AMIGO CONSTRUCTOR  20 KG',N'Pieza',N'MXN',51.9500,0.0000,16.0000,N'31201601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1293')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1293',N'pegazul_gris20',N'',N'PEGAZULEJO',N'',N'PEGAZULEJO GRIS 20 KG',N'Pieza',N'MXN',55.3699,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'902')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'902',N'PEGAZULGRI_EMB',N'',N'PEGAZULEJO',N'',N'PEGAZULEJO GRIS 20 KG EMBOLSADO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1794')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1794',N'1794',N'',N'PEGAZULEJO',N'',N'PEGAZULEJO GRIS AMIGO CONSTRUCTOR 20 KG',N'Pieza',N'MXN',47.4100,0.0000,16.0000,N'31201601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1283')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1283',N'PERDUPASTAEXT_20',N'',N'PASTA',N'',N'PERDURA PLAST PASTA EXTRAFINA 20 KG',N'Pieza',N'MXN',218.9288,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1441')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1441',N'PERFACINTA_ROLLO',N'',N'YESO',N'',N'PERFACINTA 5 CM X 76.2 M (ROLLO)',N'Pieza',N'MXN',65.8770,0.0000,16.0000,N'72152001',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1597')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1597',N'1597',N'',N'LOSAMAT',N'',N'PERFIL H 6 PARA UNION DE POLICARBONATO 6M',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102415',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1353')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1353',N'1353',N'',N'LOSAMAT',N'',N'PERFORACION DE POZO CON UN DIAMETRO DE 10 PULGADAS',N'Metro',N'MXN',0.0000,0.0000,16.0000,N'81101501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1325')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1325',N'1325',N'',N'LOSAMAT',N'',N'PERFORACION DE POZOS DE 0.60 CM DE DIAMETRO A 20 MTS DE PROFUNDIDAD',N'Metro',N'MXN',0.0000,0.0000,16.0000,N'81101501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1405')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1405',N'DOBLE_ ROSCA PERNO',N'',N'LOSAMAT',N'',N'PERNO DOBLE ROSACA 12'''' 16*305',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31161600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1501')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1501',N'1501',N'ESM_PIEDRA',N'LOSAMAT',N'',N'PIEDRA PARA ESMERIL PARA RIEL',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11101502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1451')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1451',N'PIJA _DUROCK _8X1',N'',N'YESO',N'',N'PIJA DUROCK 8X 1 1/4',N'Pieza',N'MXN',0.3300,0.0000,16.0000,N'31161500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'319')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'319',N'V100090',N'',N'Vinílicos',N'',N'PINTURA LÍNEA 1000 BLANCO 19 LT.',N'Pieza',N'MXN',1851.7241,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'341')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'341',N'VA45390',N'',N'Vinílicos',N'',N'PINTURA LÍNEA CLASSIC BASE ACCENT 19 LT.',N'Pieza',N'MXN',1292.2414,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'342')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'342',N'VA45340',N'',N'Vinílicos',N'',N'PINTURA LÍNEA CLASSIC BASE ACCENT 4 LT.',N'Pieza',N'MXN',174.0000,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'344')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'344',N'VA40090',N'',N'Vinílicos',N'',N'PINTURA LÍNEA CLASSIC BLANCO 19 LT.',N'Pieza',N'MXN',1301.5517,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'345')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'345',N'VA40030',N'',N'Vinílicos',N'',N'PINTURA LÍNEA CLASSIC BLANCO 4 LT.',N'Pieza',N'MXN',174.0000,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1828')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1828',N'VA45290',N'',N'PINTURA',N'ACUARIO',N'PINTURA LINEA CLASSIC DEEP 19 LT.',N'Pieza',N'MXN',1187.8400,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'350')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'350',N'VA45090',N'',N'Vinílicos',N'',N'PINTURA LÍNEA CLASSIC PASTEL 19 LT.',N'Pieza',N'MXN',759.1900,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'517')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'517',N'VA80040',N'',N'Vinílicos',N'',N'PINTURA LINEA COLOR PRICE BLANCO 4 LT.',N'Pieza',N'MXN',96.0700,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'303')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'303',N'VA10090',N'',N'Vinílicos',N'',N'PINTURA LÍNEA MASTER BLANCO 19 LT.',N'Pieza',N'MXN',1529.5900,0.0000,16.0000,N'31211506',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1715')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1715',N'1715',N'',N'PINTURA',N'PAYNTER',N'PINTURA PAYNTER ACCUARETE 3 AÑOS BLANCA 19 L',N'Pieza',N'MXN',504.2414,0.0000,16.0000,N'31211508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1714')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1714',N'2',N'2',N'PINTURA',N'PAYNTER',N'PINTURA PAYNTER ACCUARETE 3 AÑOS BLANCA 4 L',N'Pieza',N'MXN',134.4828,0.0000,16.0000,N'31211508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1728')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1728',N'1728',N'',N'Productos varios',N'',N'PINZA ELECTRICISTA',N'Pieza',N'MXN',0.8000,0.0000,16.0000,N'',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1800')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1800',N'1800',N'',N'ADOCRETO',N'',N'PISO BASALTEX DE 20 X 20 X 6 CM (25 PZAS X M2)',N'Pieza',N'MXN',311.1100,0.0000,16.0000,N'30131502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1264')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1264',N'MAD_PISO_TAR',N'',N'LOSAMAT',N'',N'PISO MADERA TARSIA FD CAFÉ',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'30161700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1265')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1265',N'MAD_PISO_NAT',N'',N'LOSAMAT',N'',N'PISO MADERA TARSIA FD NATURAL',N'metro cuadrado',N'MXN',0.0000,0.0000,16.0000,N'30161700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1357')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1357',N'AZULEJO_01',N'',N'PISO',N'',N'PISO RECUBRIMIENTO CERAMICO  33 X 33',N'Pieza',N'MXN',303.4483,0.0000,16.0000,N'30131704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'911')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'911',N'PSPBL20_',N'',N'PISO',N'',N'PISO SOBRE PISO BLANCO 20 KG F-800',N'Pieza',N'MXN',210.0000,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1278')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1278',N'pisopegalosabari_20',N'',N'PISO',N'',N'PISO SOBRE PISO PEGALOSA EXTRA BARI 20 KG',N'Pieza',N'MXN',184.5033,0.0000,16.0000,N'31201602',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1493')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1493',N'PISTOLA_CALAFATEO',N'',N'IMPERMEABILIZANTE',N'',N'PISTOLA DE CALAFATEO DOBLE TUBO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27112906',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1517')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1517',N'1517',N'',N'LOSAMAT',N'',N'PLACA 1/2 X 4 X 10 A-36 ROLLO',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1512')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1512',N'1512',N'',N'LOSAMAT',N'',N'PLACA 1/2 X 5 X 10 A-36 ROLLO',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1513')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1513',N'1513',N'',N'LOSAMAT',N'',N'PLACA 1/2 X 5 X 20 A-36 ROLLO',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1518')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1518',N'1518',N'',N'LOSAMAT',N'',N'PLACA 1/4 X 4 X 10 A-36 ROLLO',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1508')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1508',N'1508',N'',N'LOSAMAT',N'',N'PLACA 1/4 X 5 X 10 A-36 ROLLO',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1509')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1509',N'1509',N'',N'LOSAMAT',N'',N'PLACA 1/4 X 8 X 20 A-36 TEMPER',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1510')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1510',N'1510',N'',N'LOSAMAT',N'',N'PLACA 1/4 X 8 X 40 A-36 TEMPER',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1514')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1514',N'1514',N'',N'LOSAMAT',N'',N'PLACA 3/4 X 8 X 20 A-36 TEMPER',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1511')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1511',N'1511',N'',N'LOSAMAT',N'',N'PLACA 3/8 X 5 X 20 A-36 ROLLO',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1516')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1516',N'1516',N'',N'LOSAMAT',N'',N'PLACA 3/8 X 8 X 20 A-36 T4MPER',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1459')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1459',N'1459',N'PL_AC',N'LOSAMAT',N'',N'PLACA AC COMERCIAL DE 1/2 (4*10)',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1458')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1458',N'PL_AC',N'',N'LOSAMAT',N'',N'PLACA AC COMERCIAL DE 1/4 (4*10)',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1363')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1363',N'PLACA',N'',N'LOSAMAT',N'',N'PLACA NEGRA #3/4''''-3X 5A36-0.91',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102204',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1406')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1406',N'PR_PLACA',N'',N'LOSAMAT',N'',N'PLACA PR',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102220',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'908')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'908',N'PELICULAMNEGRA(1X3)',N'',N'PELICULA',N'',N'PLASTICO NEGRO CAL 400 (KG)',N'Kilogramo',N'MXN',52.0000,0.0000,16.0000,N'24111503',10.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1591')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1591',N'POL_6MM',N'',N'LOSAMAT',N'',N'POLICARBONATO 6MM DE 1.22 x 2.44M BRONCE',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'13102013',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'913')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'913',N'MADPP33825_52',N'',N'MADERA',N'',N'POLIN PINO 3'''' X 3'''' X 2.50 MT',N'Pieza',N'MXN',91.0019,0.0000,16.0000,N'11121616',7.6000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'914')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'914',N'MADPP44825_52',N'',N'MADERA',N'',N'POLIN PINO 4X4X8.25',N'Pieza',N'MXN',181.0345,0.0000,16.0000,N'11121616',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'917')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'917',N'POLVO_10',N'',N'POLVO',N'',N'POLVO DE PIEDRA SACO',N'Pieza',N'MXN',11.4801,0.0000,16.0000,N'11111612',50.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'918')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'918',N'POLFIN20_ENBOL',N'',N'POLVO',N'',N'POLVO FINO  EMBOLSADO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11111612',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'919')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'919',N'POLFIN20_52',N'',N'POLVO',N'',N'POLVO FINO 20 KG',N'Pieza',N'MXN',30.5515,0.0000,16.0000,N'11111612',20.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1690')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1690',N'51171501',N'',N'POLVO',N'',N'POLVO FINO PROCON 25 KG',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11111612',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'922')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'922',N'POLMINW_52',N'',N'POLVO',N'',N'POLVO MINERAL',N'Pieza',N'MXN',42.3541,0.0000,16.0000,N'31211600',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'923')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'923',N'POLVMIN_ESME',N'',N'POLVO',N'',N'POLVO MINERAL  VERDE ESMERALDA',N'Pieza',N'MXN',27.5500,0.0000,16.0000,N'31211600',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'924')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'924',N'POLVMIN_AZCEL',N'',N'POLVO',N'',N'POLVO MINERAL AZUL CELESTE',N'Pieza',N'MXN',39.4587,0.0000,16.0000,N'31211600',1.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1480')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1480',N'LLAVE_IMPAC',N'',N'LOSAMAT',N'',N'PORTABLE IMPACT WRENCH - NBL-500/LLAVE DE IMPACTO PORTÁTIL-NBL-500                    PEDIMENTO 24 16 3737 4005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1444')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1444',N'POSTE METALICO _CALIBRE 26',N'',N'YESO',N'',N'POSTE METALICO 4.10 X 3.05 CALIBRE 26 (PZA)',N'Pieza',N'MXN',55.7389,0.0000,16.0000,N'39121321',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1445')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1445',N'POSTE _METALICO _6.35',N'',N'YESO',N'',N'POSTE METALICO 6.35 X 3.05 CALIBRE 26 (PZA)',N'Pieza',N'MXN',61.4816,0.0000,16.0000,N'39121321',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1407')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1407',N'RET_ PROTEC',N'',N'LOSAMAT',N'',N'PROTECTOR RETENIDA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39122100',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1',N'1',N'',N'Productos varios',N'',N'prueba de sistema',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1825')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1825',N'1825',N'',N'MATERIAL',N'',N'PTR 1 1/2 CAL 16',N'Pieza',N'MXN',305.0633,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1282')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1282',N'1282',N'HH-PTR',N'LOSAMAT',N'',N'PTR HHSS 6X6 C3/8 12.20 MTS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1526')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1526',N'1526',N'',N'LOSAMAT',N'',N'PTR NEGRO C-14 2X2',N'Kilogramo',N'MXN',386.6800,0.0000,16.0000,N'40171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1525')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1525',N'1525',N'',N'LOSAMAT',N'',N'PTR NEGRO C-14 3X3',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102304',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1431')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1431',N'1431',N'',N'LOSAMAT',N'',N'PTR3''''X2''''C14(075'''')6.00MTS A513',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'40171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1430')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1430',N'PTR4',N'',N'LOSAMAT',N'',N'PTR4X4''''X.125''''6.10MTS A 500''''B',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'40171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1481')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1481',N'AMOLADORA_RIEL',N'',N'LOSAMAT',N'',N'RAIL PROFILE GRINDER - NGM- 6.0/AMOLADORA DE PERFIL DE TIEL- NGM- 6.0           PEDIMENTO 24 16 3737 4005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27112700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1438')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1438',N'RD+MIX_CAJA DE _22 KG',N'',N'YESO',N'',N'RD+MIX CAJA DE 22 KG',N'Pieza',N'MXN',327.8900,0.0000,16.0000,N'30111701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1439')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1439',N'RD+MIX_CUBETA DE_7.5 KG',N'',N'YESO',N'',N'RD+MIX CUBETA DE 7.5 KG',N'Pieza',N'MXN',183.9622,0.0000,16.0000,N'30111701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1237')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1237',N'1237',N'',N'Productos varios',N'',N'RECIBI DE MUNICIPIO DE PROGRESO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1464')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1464',N'RE_B',N'',N'LOSAMAT',N'',N'RECIBÍ DE SEMEX S.A. DE C.V., EL IMPORTE DE $138,671.04 (SON: CIENTO TREINTA Y OCHO MIL PESOS 04/100 M.N.) POR CONCEPTO DE PAGO DE ANTICIPO DEL 30% POR LA INSTALACION Señalética EN CALLES DE LA LOCALIDAD Y MUNICIPIO DE PROGRESO, YUCATAN.”;SEGÚN ORDEN DE',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'84111506',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1428')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1428',N'RED1',N'',N'LOSAMAT',N'',N'REDONDO 1''''A 36.6 10 MTS',N'Kilogramo',N'MXN',0.0000,0.0000,16.0000,N'30263600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1468')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1468',N'REGIS_3X3',N'',N'Ferretería',N'',N'REGISTROS 3X3',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30121714',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1469')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1469',N'REGIS_4X4',N'',N'Ferretería',N'',N'REGISTROS 4X4',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30121714',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1732')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1732',N'RDL_100',N'',N'CONTENEDORES PLASTICO',N'CHULTUNHA',N'REGISTROS DE LODO 100',N'Pieza',N'MXN',1724.0000,0.0000,16.0000,N'40101700',8.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1393')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1393',N'REM_REF',N'',N'LOSAMAT',N'',N'REMATE PREFORMADO 10',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1463')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1463',N'MONT_CARGAS',N'',N'LOSAMAT',N'',N'Renta de Minicargador 3.5 ton año 2023 incluye diesel y operación disponible para 24 horas disponibles del Del 27 de octubre al 4 de noviembre en el corredor gastronómico de la calle 47 centro , Mérida',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72141701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1792')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1792',N'RENT_VOLQ',N'',N'VOLQUETE',N'SIN MARCA',N'RENTA DE VOLQUETE',N'Volquete',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1502')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1502',N'REP_LLAVE IMP',N'',N'LOSAMAT',N'',N'REPARACIÓN LLAVE DE IMPACTO PORATÁTIL - NLB-500 INCLUYE CAMBIO DE MOTOR, MANO DE OBRA Y MANTENIMIENTO PREVENTIVO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'73152102',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1528')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1528',N'RESA_NACRETO',N'',N'IMPERMEABILIZANTE',N'',N'RESANACRETO 1 KG',N'Kilogramo',N'MXN',70.0005,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1775')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1775',N'RPR29',N'',N'ROLLO',N'',N'RODILLO BYP 9 PROFESIONAL 3/4''''',N'Pieza',N'MXN',79.5000,0.0000,16.0000,N'31211906',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1136')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1136',N'ROPI-910',N'',N'Ferretería',N'',N'RODILLO PARA PINTAR TRUPER DE 9'''' 3/8 (LISA)',N'Pieza',N'MXN',51.7155,0.0000,16.0000,N'31211917',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1743')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1743',N'1743',N'',N'ROLLO',N'',N'ROLLO DE METAL DESPLEGADO .91 X 11 M',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102004',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'958')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'958',N'ROLLOPLASTICO3ML',N'',N'ROLLO',N'',N'ROLLO PLASTICO NEGRO 3 ML DE ANCHO',N'Pieza',N'MXN',2641.5992,0.0000,16.0000,N'24111503',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'959')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'959',N'ROLL_TUPSS1/2100',N'',N'ROLLO',N'',N'ROLLO TUPSSA FLEX 1/2X100 MTS C/GUIA ECONOMICO',N'Pieza',N'MXN',502.0900,0.0000,16.0000,N'39131700',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'966')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'966',N'ROLLPOLO_GUIA',N'',N'ROLLO',N'',N'ROLLO TUPSSAFLEX 3/4 X 50 MTRS C/GUIA REFORZADO',N'Pieza',N'MXN',458.1700,0.0000,16.0000,N'39131700',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1744')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1744',N'1744',N'',N'Productos varios',N'',N'RONDANA PLANA GALVANIZADA DE 1/4 PZA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31161800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1233')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1233',N'SAS_CRI',N'',N'MATERIAL',N'',N'SASCAHAB CRIVADO 1/4 A 0 (30 M3)',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1080')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1080',N'SASCAHAB_FINO_M3',N'',N'MATERIAL',N'',N'SASCAHAB FINO 2 A 0 (30 M3)',N'Metro cúbico',N'MXN',0.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1252')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1252',N'SEALCIMPCEM',N'',N'CEMENTO',N'',N'SEAL COTE IMPER CEMENTICO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'12164900',22.6800,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'358')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'358',N'SA94090',N'',N'Vinílicos',N'',N'SELLADOR CONTRA ALKALI CUBETA 19 LT.',N'Pieza',N'MXN',1240.0000,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'359')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'359',N'SA94040',N'',N'Vinílicos',N'',N'SELLADOR CONTRA ALKALI GALÓN 4 LT.',N'Pieza',N'MXN',272.2600,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1797')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1797',N'1797',N'',N'SELLADOR',N'ALVAMEX',N'SELLADOR VINILICO ALVAMEX 1 L',N'Pieza',N'MXN',88.5500,0.0000,16.0000,N'31211704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'362')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'362',N'SA90610',N'',N'Vinílicos',N'',N'SELLAMURO 501 5X1 1 LT. ACUARIO',N'Pieza',N'MXN',65.0014,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'363')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'363',N'SA90690',N'',N'Vinílicos',N'',N'SELLAMURO 501 5X1 CUBETA 19 LT.',N'Pieza',N'MXN',1297.7155,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'364')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'364',N'SA90640',N'',N'Vinílicos',N'',N'SELLAMURO 501 5X1 GALÓN 4 LT.',N'Pieza',N'MXN',226.6708,0.0000,16.0000,N'31211502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1764')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1764',N'1764',N'',N'ACERO',N'',N'SERVICIO DE CORTE',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'73121601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1768')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1768',N'MANDES_0017',N'',N'DESALOJO',N'',N'SERVICIO DE DESALOJO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1474')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1474',N'1474',N'',N'LOSAMAT',N'',N'SERVICIO DE GONDOLA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11111502',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1535')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1535',N'SER_MANT_GRAL',N'',N'LOSAMAT',N'',N'Servicio de mantenimiento general en la oficina de jardines del Norte',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1765')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1765',N'SRV_OPER0001',N'',N'LOSAMAT',N'',N'SERVICIO DE OPERADOR PARA TRANSPORTE',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'78101800',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1762')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1762',N'SERGEN_001',N'',N'LOSAMAT',N'',N'SERVICIOS GENERALES',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72154066',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1749')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1749',N'1749',N'',N'CEMENTO',N'SIKA',N'SIKA GROUT CONSTRUCTOR  22 KG',N'Pieza',N'MXN',461.0905,0.0000,16.0000,N'30111504',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1284')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1284',N'SILFLO_220MORTERO',N'',N'CEMENTO',N'',N'SILFLO 220 MORTERO AUTONIVELANTE 22.7 KG',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1290')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1290',N'SILFLOPREM_19',N'',N'SELLADOR',N'',N'SILFLO PREMIER (BASE DE AUTONIVELANTE) 19L',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'12164900',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1504')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1504',N'1504',N'SILPRO_COTE',N'PEGAZULEJO',N'',N'SILPRO FINISH COTE',N'Saco',N'MXN',0.0000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1503')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1503',N'SILPRO_PATCH',N'',N'PEGAZULEJO',N'',N'SILPRO PRIME PATCH',N'Saco',N'MXN',0.0000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1491')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1491',N'SILPREPVOH',N'',N'IMPERMEABILIZANTE',N'',N'SILPRO REPAIR VOH',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1499')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1499',N'1499',N'',N'LOSAMAT',N'',N'SINGLE HEAD BOLT WRENCH NLB-300/LAVE DE PERNO DE CABEZAL UNICO NLB-300/ PEDIMENTO 241637374005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'970')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'970',N'SOGA_00',N'',N'SOGA',N'',N'SOGA',N'Pieza',N'MXN',101.9131,0.0000,16.0000,N'31151504',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1461')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1461',N'SOL_1.2',N'',N'LOSAMAT',N'',N'SOLERA DE 1/2 X 4',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31231402',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1460')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1460',N'SOL_1.4',N'',N'LOSAMAT',N'',N'SOLERA DE 1/4 X 4',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31231402',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1266')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1266',N'FR_CAR',N'',N'LOSAMAT',N'',N'SUMINISTRO CARGADOR FRONTAL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'22101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1267')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1267',N'DOSS_COM',N'',N'LOSAMAT',N'',N'SUMINISTRO COMPRESOR DOSAN',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40151600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1305')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1305',N'1305',N'',N'LOSAMAT',N'',N'SUMINISTRO DE ABRAZADERA HIDROTOMA 3'''' X 1/2 DIAM',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40173800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1300')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1300',N'1300',N'',N'LOSAMAT',N'',N'SUMINISTRO DE CRUZ DE PVC  HIDRAULICO DE 75 MM 3''''X 3'''' DE DIAMETRO  TIPO ANGER HIDRAULICO PARA AREA DE INTERCONEXION, INCLUYE: ANILLOS DE HULE, MATERIALES.',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40172700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1682')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1682',N'1682',N'',N'LOSAMAT',N'',N'SUMINISTRO DE EQUIPO PLANTA ELECTRICA A BASE DIESEL A 230F3F ABIERTO, DE 18KW/22KVA                                                                 SUMINISTRO DE SERVICIO EN PUESTA EN MARCHA, YA INCLUIDA                        INCLUYE TANQUE DE 400 L',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'26111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1301')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1301',N'1301',N'',N'LOSAMAT',N'',N'SUMINISTRO DE JUNTA GIUBAULT DE FO.FO DE 3'''' DE DIAMETRO  PARA AREA DE INTERCONEXION, INCLUYE: GOMA PARA JUNTA GIUBAULT, TORNILLOS Y MATERIALES',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40173100',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1304')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1304',N'1304',N'',N'LOSAMAT',N'',N'SUMINISTRO DE JUNTA GIUBAULT DE FO.FO DE 4'''' DE DIAMETRO PARA AREA DE INTERCONEXION, INCLUYE: GOMA PARA JUNTA GIUBAULT, TORNILLOS Y MATERIALES',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40173100',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1600')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1600',N'SUM_MAQUI',N'',N'LOSAMAT',N'',N'SUMINISTRO DE MAQUINARIA',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72141701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1302')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1302',N'1302',N'',N'LOSAMAT',N'',N'SUMINISTRO DE TAPON CAMPANA DE 75 MM (3'''') DE DIAMETRO DE PVC TIPO ANGER HIDRAULICO PARA AREA DE INTERCONEXION, INCLUYE ANILLO DE HULE Y MATERIALES.',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40173500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1299')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1299',N'1299',N'',N'LOSAMAT',N'',N'SUMINISTRO DE TUBERIA DE PVC RIGIDO CON COPLE INTEGRAL TIPO ANGER DE 75 MM (3'''') DE DIAMETRO Y RD_32.5',N'Metro',N'MXN',0.0000,0.0000,16.0000,N'40171600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1306')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1306',N'1306',N'',N'LOSAMAT',N'',N'SUMINISTRO DE TUBO RAMAL D/20 MM DIAM. CLASE 10',N'Metro',N'MXN',0.0000,0.0000,16.0000,N'40171600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1303')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1303',N'1303',N'',N'LOSAMAT',N'',N'SUMINISTRO E INSTALACION DE CODO DE PVC HIDRAULICO DE 3X11'''', INCLUYE:ANILLO DE HULE, MATERIALES',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40173500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'976')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'976',N'TABLA_PINO1X8X8.25',N'',N'MADERA',N'',N'TABLA PINO 2.5CM X 20CM X 2.5MTS',N'Pieza',N'MXN',91.0176,0.0000,16.0000,N'11121616',5.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'977')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'977',N'TABLA_PINO1X10X8.25',N'',N'MADERA',N'',N'TABLA PINO 2.5CM X 25CM X 2.5 MTS',N'Pieza',N'MXN',114.0003,0.0000,16.0000,N'11121616',6.5400,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'978')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'978',N'TABLA_PINO1X12X8.25',N'',N'MADERA',N'',N'TABLA PINO 2.5CM X 30CM X2.5MTS',N'Pieza',N'MXN',139.2614,0.0000,16.0000,N'11121616',7.6000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1793')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1793',N'1793',N'',N'MATERIAL',N'',N'TAMBOR 200 LTS',N'Pieza',N'MXN',200.0000,0.0000,16.0000,N'24112108',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'980')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'980',N'TANGIT240_50',N'',N'TANGIT',N'',N'TANGIT PEGAMENTO PARA PVC RIGIDO 240 ML',N'Pieza',N'MXN',285.5000,0.0000,16.0000,N'31201610',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1470')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1470',N'TAPA_3X3',N'',N'Ferretería',N'',N'TAPAS 3X3',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121303',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1471')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1471',N'TAPA_4X4',N'',N'Ferretería',N'',N'TAPAS 4X4',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121406',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'981')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'981',N'TARIMA01_00',N'',N'TARIMA',N'',N'TARIMA',N'Pieza',N'MXN',69.1254,0.0000,16.0000,N'11121616',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1719')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1719',N'TARIMA02',N'',N'TARIMA',N'',N'TARIMA CEMENTERA',N'Pieza',N'MXN',118.9854,0.0000,16.0000,N'24112701',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1498')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1498',N'TENSOR_HIDR',N'',N'LOSAMAT',N'',N'TENSOR HIDRAULICO DE RIELES. FABRICANTE LIAONING PUBLIC WORKS RAILWAY EQUIPMENT MANUFACTURING CO., LTD. MODELO YLS- 9001 BOMBA DIÉSEL HONDA. NÚMERO DE SERIE N4C* GXV160 GJAAH3662660. PEDIMENTO 241637374005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'23153000',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1612')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1612',N'TERM_SEC01',N'',N'TUPSSA',N'',N'TERMICO P/SECADORA C/PUENTE',N'Pieza',N'MXN',346.0000,0.0000,16.0000,N'52151505',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1611')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1611',N'TER_TER01',N'',N'TUPSSA',N'',N'TERMOSTATO TERMICO S/N DISIPADOR',N'Pieza',N'MXN',181.0000,0.0000,16.0000,N'52151505',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'986')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'986',N'THERMOCB38_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK CEMENTO BLANCO 3.8 LTS',N'Pieza',N'MXN',236.7486,0.0000,16.0000,N'12164900',4.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'989')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'989',N'THERMOEAF19_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK EMMULSION ASFALTICA FIBRATADA 19 LTS',N'Pieza',N'MXN',504.9349,0.0000,16.0000,N'12164900',19.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'993')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'993',N'THERMOFMB538_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK FIBERMAX 5 AÑOS BLANCO 3.8 LTS',N'Pieza',N'MXN',320.2567,0.0000,16.0000,N'12164900',4.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'996')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'996',N'THERMORD110100_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK REFUERZO DOBLE 1.10X100M',N'Pieza',N'MXN',1261.2800,0.0000,16.0000,N'12164900',15.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'997')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'997',N'THERMORS11595_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK REFUERZO SENCILLO 1.15X95M',N'Pieza',N'MXN',452.5700,0.0000,16.0000,N'12164900',15.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'998')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'998',N'THERS_10MC',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK REFUERZO SENSILLO 1.15X9.5M (10 METROS, CORTESIA)',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'12164900',2.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'999')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'999',N'THERMOS19_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK SELLO 19 LTS',N'Pieza',N'MXN',529.9621,0.0000,16.0000,N'12164900',19.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1000')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1000',N'THERMOS4_09',N'',N'IMPERMEABILIZANTE',N'THERMOTEK',N'THERMOTEK SELLO 3.8 LTS',N'Pieza',N'MXN',184.6800,0.0000,16.0000,N'12164900',4.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1685')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1685',N'TINA_TRI_1100L',N'',N'CONTENEDORES PLASTICO',N'',N'TINACO TRICAPA 1100 L',N'Pieza',N'MXN',1917.2414,0.0000,16.0000,N'24112600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1683')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1683',N'TINA_TRI_450L',N'',N'CONTENEDORES PLASTICO',N'',N'TINACO TRICAPA 450 L',N'Pieza',N'MXN',1140.6430,0.0000,16.0000,N'24112600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1684')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1684',N'TINA_TRI_600L',N'',N'CONTENEDORES PLASTICO',N'',N'TINACO TRICAPA 600 L',N'Pieza',N'MXN',1406.8966,0.0000,16.0000,N'24112600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1689')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1689',N'TINA_TRI_750L',N'',N'CONTENEDORES PLASTICO',N'',N'TINACO TRICAPA 750 L',N'Pieza',N'MXN',1582.7586,0.0000,16.0000,N'24112600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1408')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1408',N'TIR_T2',N'',N'LOSAMAT',N'',N'TIRANTE T2 1.43 MTS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1450')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1450',N'TORNILLO --NEGRO',N'',N'YESO',N'',N'TORNILLO NEGRO 6X1 PZA',N'Pieza',N'MXN',0.1600,0.0000,16.0000,N'31161500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1452')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1452',N'TORNILLO-_TXP _8X1',N'',N'YESO',N'',N'TORNILLO TXP 8X1/2 PUNTA BROCA PZA',N'Pieza',N'MXN',0.1200,0.0000,16.0000,N'31161500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1531')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1531',N'1531',N'',N'LOSAMAT',N'',N'TRABAJOS DE CANALIZACION',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1466')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1466',N'1466',N'',N'LOSAMAT',N'',N'TRABAJOS DE CORTE, DESBASTE Y PERFORACION DE SOLERA DE ALUMINIO DE 1''''X1/4 CON DOS PERFORACIONES DE 5/6'''' PARA HERRAJE DE NOMENCLAURA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1506')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1506',N'1506',N'',N'LOSAMAT',N'',N'TRABAJOS DE MANTENIMIENTO GENERAL DE OFICINAS',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1557')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1557',N'1557',N'TRAB_ MANT',N'LOSAMAT',N'',N'TRABAJOS DE MANTENIMIENTO Y REPARACIONES DE ALBAÑILERIA PINTURA Y PLOMERIA EN DIFERENTES ESPACIOS DEL EDIFICIO CENTRAL DE LA UADY: 1. BAÑO CUARTO DE MÚSICA 2. BAÑO MUJERES CENTRAL 3. BAÑO HOMBRES CENTRAL Y SALON DE DANZA',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1556')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1556',N'TRAB_MANT',N'',N'LOSAMAT',N'',N'TRABAJOS DE MANTENIMIENTO Y REPARACIONES DE ALBAÑILERIA: PICADO DE GRIETAS, COLADERAS, RESANES, ACABADOS, PINTURA E IMPERMEABILIZACION EN DIFERENTES ESPACIOS DEL AUDITORIO EDUARDO URZAIZ RODRIGUEZ: UADY CAMPUS CIENCIAS SOCIALES , AZOTEA AUDITORIO Y PLANT',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1547')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1547',N'ELEC_PLOM',N'',N'LOSAMAT',N'',N'Trabajos varios de electricidad. Plomería en Bony Lingerie',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72101500',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1326')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1326',N'1326',N'',N'LOSAMAT',N'',N'TRASLADO DE EQUIPO DE PERFORACION Y PERSONAL AL SITIO DE PROYECTO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'81102200',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1279')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1279',N'ESTRUC_TUBO',N'',N'LOSAMAT',N'',N'TUBO ESTRUCTURAL 1 1/2 C40',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1280')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1280',N'ESTRUCT_TUBO 6',N'',N'LOSAMAT',N'',N'TUBO ESTRUCTURAL 6 CED ESPESOR 1/4 A 6.10',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'40171501',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1620')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1620',N'TUBO_GALV1',N'',N'TUPSSA',N'',N'TUBO NEGRO C-30 - 3/4 6M',N'Pieza',N'MXN',156.2500,0.0000,16.0000,N'30101804',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1486')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1486',N'1486',N'TUBO_NEGRO',N'LOSAMAT',N'',N'TUBO NEGRO SOLDABLE 2 1/2'''' C80',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'20121508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1217')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1217',N'tubocim_15_30',N'',N'tubocimbra',N'',N'TUBOCIMBRA 30 CM X 3.00 MT',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30161906',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1167')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1167',N'TUBLA_21',N'',N'ACERO',N'',N'TUBULAR 2 X 1',N'Pieza',N'MXN',181.0345,0.0000,16.0000,N'31152200',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1292')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1292',N'TUB_3X1.5',N'',N'ACERO',N'',N'TUBULAR 3 X 1 1/2',N'Pieza',N'MXN',251.7604,0.0000,16.0000,N'31152200',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1711')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1711',N'T4X112',N'',N'ACERO',N'SIN MARCA',N'TUBULAR 4 X 1 1/2',N'Pieza',N'MXN',314.1500,0.0000,16.0000,N'31152200',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1400')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1400',N'OJO_TUERCA',N'',N'LOSAMAT',N'',N'TUERCA OJO',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'31162404',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1242')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1242',N'UNISTU0025',N'',N'YESO',N'ESTUCOS',N'UNIBLOCK STUCCO 25K',N'Saco',N'MXN',177.5862,0.0000,16.0000,N'30111604',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1456')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1456',N'PICKUP_2022',N'',N'LOSAMAT',N'',N'UNIDAD EN ESTADO EN QUE SE ENCUENTRA MARCA VOLKSWAGEN MOD 2016 LINEA 2FL CRAFTER No. CHASIS , COMBUSTIBLE DIESEL NUMERO DE SERIE WV1DH22F0G7008341 W-V- Uno-D-H-Dos-Dos-F-Cero-G-Siete-Cero-Cero-Ocho-Tres-Cuatro-Uno NUMERO DE MOTOR CKU089526 COLOR',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'25101500',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1545')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1545',N'1545',N'',N'LOSAMAT',N'',N'UNIVERSAL POWER
WRENCH – NLB-600/LLAVE
UNIVERSAL ELÉCTRICA –
NLB-600 PEDIMENTO 4014219-1640',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'72141700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1479')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1479',N'LLAVE_UNIV',N'',N'LOSAMAT',N'',N'UNIVERSAL POWER WRENCH-NLB-600/LLAVE UNIVERSAL ELÉCTRICA- NLB-600                  
PEDIMENTO:24 16 3737 4005203',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1539')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1539',N'1539',N'',N'LOSAMAT',N'',N'UNIVERSAL POWER WRENCH-NLB-600/LLAVE UNIVERSAL ELÉCTRICA- NLB-600                   No. de Serie SHK* JH168F GCAWH - 1968837 PEDIMENTO 242816404012673',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1540')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1540',N'1540',N'',N'LOSAMAT',N'',N'UNIVERSAL POWER WRENCH-NLB-600/LLAVE UNIVERSAL ELÉCTRICA- NLB-600                   No. Serie SHK* JH168F GCAWH - 2280002 PEDIMENTO 242816404012673',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'27111700',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1617')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1617',N'BOMAB_0001',N'',N'Productos varios',N'',N'VALVULA MABIFOLD F8529702',N'Pieza',N'MXN',10607.0000,0.0000,16.0000,N'40141600',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1015')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1015',N'VARI100_00',N'',N'ACERO',N'',N'VARILLA CORRUGADA 1',N'Pieza',N'MXN',767.7171,0.0000,16.0000,N'30102404',48.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1707')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1707',N'VARI112_00',N'',N'ACERO',N'',N'VARILLA CORRUGADA 1'''' 1/2',N'Pieza',N'MXN',1777.7800,0.0000,16.0000,N'30102404',107.5000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1016')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1016',N'VARI050_00',N'',N'ACERO',N'',N'VARILLA CORRUGADA 1/2',N'Pieza',N'MXN',181.6861,0.0000,16.0000,N'30102404',12.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1017')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1017',N'VARI075_00',N'',N'ACERO',N'',N'VARILLA CORRUGADA 3/4',N'Pieza',N'MXN',458.3758,0.0000,16.0000,N'30102404',27.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1018')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1018',N'VARI037_00',N'',N'ACERO',N'',N'VARILLA CORRUGADA 3/8',N'Pieza',N'MXN',115.3863,0.0000,16.0000,N'30102404',7.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1019')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1019',N'VARI062_00',N'',N'ACERO',N'',N'VARILLA CORRUGADA 5/8',N'Pieza',N'MXN',317.3317,0.0000,16.0000,N'30102404',18.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1763')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1763',N'1763',N'',N'ACERO',N'',N'VARILLA CORRUGADA DE 1 1/4',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30102404',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1020')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1020',N'VARIMAD825',N'',N'MADERA',N'',N'VARILLA PINO  1 X 2 X 8.25 PZA',N'Pieza',N'MXN',23.9838,0.0000,16.0000,N'11121616',1.8600,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1593')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1593',N'JEEP_SHAHARA',N'',N'LOSAMAT',N'',N'VENTA DE VEHICULO USADO EN LAS CONDICIONES QUE SE ENCUENTRA JEEP WRANGLER UNLIMITED SHAHARA 4X4  MARCA CHRYSLER MODELO 2016, COLOR EXTERIOR BLANCO BRILLANTE COLOR INTERIOR BEIGE OBSCURO, CLAVE VEHI: 0011057, HECHO EN USA No. DE SERIE 1C4BJWEG3GL181716',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'25101503',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1281')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1281',N'IPR VIGA',N'',N'LOSAMAT',N'',N'VIGA IPR 10X4 EB 17.9 K/MT 12.20MT',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30101704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1364')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1364',N'VIGA IPR',N'',N'LOSAMAT',N'',N'VIGA IPR 4*4 (101.6*101.6) 19.3 K6/MT 13LN/FTA 12.20 6-50',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'30101704',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1374')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1374',N'VIGA125_101',N'',N'VIGA',N'',N'VIGA PREFABRICADA 12-5 MAPSA  Metro lineal',N'METRO LINEAL',N'MXN',82.0000,0.0000,16.0000,N'30101717',21.5000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1382')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1382',N'VIGA125_201',N'',N'VIGA',N'',N'VIGA PREFABRICADA 12-5 Metro lineal',N'METRO LINEAL',N'MXN',73.2796,0.0000,16.0000,N'30101717',22.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1375')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1375',N'VIGA125_151',N'',N'VIGA',N'',N'VIGA PREFABRICADA 12-5 MITZA  Metro lineal',N'METRO LINEAL',N'MXN',92.7800,0.0000,16.0000,N'30101717',21.5000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1376')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1376',N'VIGA_12_5_PREDE1',N'',N'VIGA',N'',N'VIGA PREFABRICADA 12-5 PREDECO Metro lineal',N'METRO LINEAL',N'MXN',0.0000,0.0000,16.0000,N'30101717',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1386')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1386',N'VIGA206_101',N'',N'VIGA',N'',N'VIGA PREFABRICADA 20-6 MAPSA  Metro lineal',N'METRO LINEAL',N'MXN',162.1000,0.0000,16.0000,N'30101717',30.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1387')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1387',N'VIGA206_151',N'',N'VIGA',N'',N'VIGA PREFABRICADA 20-6 MITZA  Metro lineal',N'METRO LINEAL',N'MXN',156.2500,0.0000,16.0000,N'30101717',30.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1521')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1521',N'1521',N'',N'LOSAMAT',N'',N'VISITA TÉCNICO',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72151802',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1798')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1798',N'1798',N'',N'BLOCK',N'',N'VITRO BLOCK GREEN BASIC',N'Pieza',N'MXN',120.0000,0.0000,16.0000,N'30131508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1361')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1361',N'VITRO_AZUL',N'',N'BLOCK',N'',N'VITROBLOCK AZUL BURBUJA',N'Pieza',N'MXN',86.7709,0.0000,16.0000,N'30131508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1360')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1360',N'VITRO_BLOCK',N'',N'BLOCK',N'',N'VITROBLOCK CLARO',N'Pieza',N'MXN',71.5626,0.0000,16.0000,N'30131508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1712')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1712',N'354874',N'',N'BLOCK',N'',N'VITROBLOCK COLOR AZUL',N'Pieza',N'MXN',98.6000,0.0000,16.0000,N'30131508',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1722')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1722',N'DESV_037',N'',N'DESALOJO',N'',N'VOLQUETE 7M DESALOJO DE BASURA O MIXTO CON PERSONAL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1721')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1721',N'DESV_027',N'',N'DESALOJO',N'',N'VOLQUETE 7M DESALOJO DE ESCOMBRO O PRODUCTO DE DEMOLICION CON PERSONAL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1720')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1720',N'DESV_017',N'',N'DESALOJO',N'',N'VOLQUETE 7M DESALOJO DE MATERIAL DE EXCAVACION CON PERSONAL',N'Servicio',N'MXN',0.0000,0.0000,16.0000,N'72153507',0.0000,1,1,0,0,1,0,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1033')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1033',N'VOQ_CEM01',N'',N'VOLQUETE',N'',N'VOLQUETE CEMENTANTE',N'Pieza',N'MXN',650.0000,0.0000,16.0000,N'30111601',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1037')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1037',N'VOLQG_52',N'',N'VOLQUETE',N'',N'VOLQUETE DE GRAVA DE 3/4',N'Pieza',N'MXN',1721.0259,0.0000,16.0000,N'30111800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1038')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1038',N'VOLQGRVI_52',N'',N'VOLQUETE',N'',N'VOLQUETE DE GRAVILLA',N'Pieza',N'MXN',1140.0000,0.0000,16.0000,N'11111611',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1039')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1039',N'VOLQGRVO_52',N'',N'VOLQUETE',N'',N'VOLQUETE DE GRAVON',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'11111611',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1040')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1040',N'VOLQP_52',N'',N'VOLQUETE',N'',N'VOLQUETE DE MATERIAL PARA CIMENTACIÓN',N'Pieza',N'MXN',900.0000,0.0000,16.0000,N'11111608',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1044')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1044',N'VOLQPL_52',N'',N'VOLQUETE',N'',N'VOLQUETE DE POLVO',N'Pieza',N'MXN',1457.5757,0.0000,16.0000,N'11111612',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1731')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1731',N'1731',N'',N'VOLQUETE',N'.',N'VOLQUETE DE SASCAB (CEMENTANTE) 3'''' A 0',N'Pieza',N'MXN',200.0000,0.0000,16.0000,N'11111608',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1045')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1045',N'VOLQSASF_2',N'',N'VOLQUETE',N'',N'VOLQUETE DE SASCAB FINO 2-0',N'Pieza',N'MXN',1584.0000,0.0000,16.0000,N'30111800',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1050')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1050',N'ESCFIJV_10',N'',N'VOLQUETE',N'',N'VOLQUETE ESCOMBRO FINO JASPEADO',N'Pieza',N'MXN',840.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1052')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1052',N'ESCGRUJV_10',N'',N'VOLQUETE',N'',N'VOLQUETE ESCOMBRO GRUESO JASPEADO',N'Pieza',N'MXN',810.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1161')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1161',N'MATBAS112_0',N'',N'MATERIAL',N'',N'VOLQUETE MATERIAL BASE 1 1/2 A 0',N'Pieza',N'MXN',960.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1054')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1054',N'MATEBASE_2',N'',N'VOLQUETE',N'',N'VOLQUETE MATERIAL BASE 2-0',N'Pieza',N'MXN',1088.7336,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1261')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1261',N'volq_matrelgreña',N'',N'VOLQUETE',N'',N'VOLQUETE MATERIAL DE RELLENO GREÑA',N'Pieza',N'MXN',250.0000,0.0000,16.0000,N'11111502',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1826')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1826',N'1826',N'',N'MATERIAL',N'',N'VOLTEADOR DE 11 X 5 ALUMINIO',N'Pieza',N'MXN',73.2759,0.0000,16.0000,N'27112200',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1609')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1609',N'NEW_BRAND',N'',N'LOSAMAT',N'',N'XCMG 2023 NEW BRAND WHEEL LOADER ZL50GN QTY:1 UNIT PIN NO:1223E006611 CHASIS NO; XUG0050GEPCB11597 H.S. CODE: 8429.5100 EN EL ESTADO EN QUE SE ENCUENTRA',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'22101509',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1680')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1680',N'XCGM_EXC',N'',N'LOSAMAT',N'',N'XCMG EXCAVADORA XE215DA USADA número de serie XUGA2151TRKA12548 Motor: 90284815 CONFIURACIÓN: CAMBIADOR DE DURMIENTES DE VÍAS FÉRREAS',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'22101526',0.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1056')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1056',N'YESO40_25',N'',N'YESO',N'',N'YESO 40 KG',N'Pieza',N'MXN',184.7380,0.0000,16.0000,N'30111701',40.0000,1,0,0,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1196')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1196',N'yeso_x_kilo',N'',N'YESO',N'',N'YESO POR KILO',N'Kilogramo',N'MXN',4.6185,0.0000,16.0000,N'30111701',1.0000,1,0,1,1,1,1,0,0,0);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE SourceKey=N'1394')
BEGIN
    INSERT INTO dbo.MATERIALS (SourceKey,PartNumber,Barcode,[Group],Brand,Description,UnitOfMeasure,Currency,UnitCost,SuggestedPrice,TaxRate,SatCode,WeightKg,IsActive,IsService,IsFinishedProduct,IsPurchasable,IsSellable,IsInventoryTracked,MinimumStock,ReorderPoint,MaximumStock)
    VALUES (N'1394',N'ESTAÑ_ZAPATA',N'',N'LOSAMAT',N'',N'ZAPATA DE COBRE ESTAÑADO CAL. 250 2 BARR',N'Pieza',N'MXN',0.0000,0.0000,16.0000,N'39121311',0.0000,1,0,0,1,1,1,0,0,0);
END;
