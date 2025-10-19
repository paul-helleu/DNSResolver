namespace Server;

public class DnsFileReader
{
    private readonly string _filePath;
    private readonly char _columnSeparator;

    private const char DefaultSeparator = ',';
    private const int DomainNameColumnIndex = 0;

    public DnsFileReader(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Aucun fichier trouvé: {Path.GetFullPath(filePath)}");
        }

        _filePath = filePath;
        _columnSeparator = DefaultSeparator;
    }

    public DnsFileReader(string filePath, char separator)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Aucun fichier trouvé: {Path.GetFullPath(filePath)}");
        }

        _filePath = filePath;
        _columnSeparator = separator;
    }
    
    public string ExtractDataFromFile(string domainName, QueryType queryType)
    {
        var normalizedDomainName = NormalizeDomainName(domainName);
        var targetColumnIndex = MapQueryTypeToColumnIndex(queryType);

        var fileLines = File.ReadLines(_filePath);
        
        foreach (var line in fileLines.Skip(1)) // Skip header row
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var columns = line.Split(_columnSeparator);
            
            if (columns.Length <= targetColumnIndex)
                continue;

            var currentDomainName = columns[DomainNameColumnIndex].Trim();
            
            if (string.Equals(currentDomainName, normalizedDomainName, StringComparison.OrdinalIgnoreCase))
            {
                var recordValue = columns[targetColumnIndex].Trim();
                
                if (string.IsNullOrWhiteSpace(recordValue))
                {
                    throw new UnknowDomainNameException(
                        $"Aucune valeur {queryType} trouvée pour {normalizedDomainName}");
                }
                
                return recordValue;
            }
        }
    
        throw new UnknowDomainNameException(
            $"Impossible de trouver l'enregistrement {queryType} pour {normalizedDomainName}");
    }

    private static string NormalizeDomainName(string domainName)
    {
        return domainName.Trim().Trim('.').ToLowerInvariant();
    }

    private static int MapQueryTypeToColumnIndex(QueryType queryType)
    {
        return queryType switch
        {
            QueryType.A => 1,
            QueryType.Aaaa => 2,
            QueryType.Mx => 3,
            _ => throw new NotSupportedException($"Le type de requête {queryType} n'est pas supporté.")
        };
    }
}