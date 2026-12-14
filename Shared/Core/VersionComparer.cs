namespace PolyModLauncher.Core;

public static class VersionComparer
{
    public static int Compare(string left, string right)
    {
        string[] leftParts = left.Split('-', 2);
        string[] rightParts = right.Split('-', 2);

        int comparison = CompareLabels(leftParts[0].Split('.'), rightParts[0].Split('.'), shorterIsLower: false);
        if (comparison != 0)
            return comparison;

        bool leftIsPrerelease = leftParts.Length > 1;
        bool rightIsPrerelease = rightParts.Length > 1;
        if (leftIsPrerelease != rightIsPrerelease)
            return leftIsPrerelease ? -1 : 1;

        if (!leftIsPrerelease)
            return 0;

        return CompareLabels(leftParts[1].Split('.'), rightParts[1].Split('.'), shorterIsLower: true);
    }

    private static int CompareLabels(string[] left, string[] right, bool shorterIsLower)
    {
        for (int index = 0; index < Math.Max(left.Length, right.Length); index++)
        {
            if (shorterIsLower && index >= left.Length)
                return -1;
            if (shorterIsLower && index >= right.Length)
                return 1;

            string leftLabel = index < left.Length ? left[index] : "0";
            string rightLabel = index < right.Length ? right[index] : "0";

            int comparison;
            if (int.TryParse(leftLabel, out int leftNumber) && int.TryParse(rightLabel, out int rightNumber))
                comparison = leftNumber.CompareTo(rightNumber);
            else
                comparison = string.Compare(leftLabel, rightLabel, StringComparison.OrdinalIgnoreCase);

            if (comparison != 0)
                return comparison;
        }

        return 0;
    }
}
