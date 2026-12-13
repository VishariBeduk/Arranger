SELECT i."FileId", d."HostName", d."Drive", l."Path", i."Name", e."Name" AS "Extension",
       i."Size", i."Checksum", i."Created"
FROM "Indices" i
JOIN "Locations"  l ON l."LocationId"  = i."LocationId"
JOIN "Drives"     d ON d."DriveId"     = l."ServerDriveId"
JOIN "Extensions" e ON e."ExtensionId" = i."ExtensionId"
WHERE i."Name" = '140802_1306_D71_DSC_9770'
ORDER BY d."HostName", d."Drive", l."Path", e."Name";