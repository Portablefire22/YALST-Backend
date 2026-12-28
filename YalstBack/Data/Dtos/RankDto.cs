namespace YalstBack.Data.Dtos;

public class RankDto
{
    public long Time { get; set; }
    public string QueueType { get; set; }
    public string Tier { get; set; }
    public int Rank { get; set; }
    public int LeaguePoints { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    
    
    public static RankDto? HighestRank(RankDto? rank1, RankDto? rank2)
    {
        if (rank1 == null && rank2 != null) return rank2;
        if (rank2 == null && rank1 != null) return rank1;
        if (rank1 == null && rank2 == null) return null;
        
        var rankTier = rank1.Rank;
        var rank2Tier = rank2.Rank;

        var rank1Total = (rank1.TierStringToInt() * 400) + ((rankTier - 1) * 100) + rank1.LeaguePoints;
        var rank2Total = (rank2.TierStringToInt() * 400) + ((rank2Tier - 1) * 100) + rank2.LeaguePoints;

        return rank1Total >= rank2Total ? rank1 : rank2;
    }
    
    public int TierStringToInt()
    {
        return Tier switch
        {
            "Iron" => 0,
            "Bronze" => 1,
            "Silver" => 2,
            "Gold" => 3,
            "Platinum" => 4,
            "Emerald" => 5,
            "Diamond" => 6,
            "Master" => 7,
            "Grandmaster" => 8,
            "Challenger" => 9,
            "Salt" => 0,
            "Wood" => 1,
            "Legend" => 3,
            _ => throw new ArgumentOutOfRangeException()
        };
    }


    public string RankString()
    {
        return Rank switch
        {
            1 => "IV",
            2 => "III",
            3 => "II",
            4 => "I",
            _ => throw new ArgumentOutOfRangeException()
        };
    }
    
    public string AsString()
    {
        var str = Tier;

        if (Tier is not "Master" or "Grandmaster" or "Challenger")
        {
            str += $" {RankString()}";
        }
        
        str += $" {LeaguePoints} LP";
        
        if (QueueType == "RANKED_FLEX_SR") str += " (Flex)";

        return str;
    }
    
}