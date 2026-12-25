```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    15.07 ns |     0.613 ns |   0.034 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 3,120.61 ns |   297.465 ns |  16.305 ns | 207.03 |    1.02 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 3,105.85 ns |   325.761 ns |  17.856 ns | 206.05 |    1.10 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,866.68 ns | 2,767.618 ns | 151.703 ns | 256.52 |    8.73 |    5 | 0.0153 | 0.0114 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   109.70 ns |    27.486 ns |   1.507 ns |   7.28 |    0.09 |    2 | 0.0019 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   203.84 ns |    54.686 ns |   2.998 ns |  13.52 |    0.17 |    3 | 0.0052 |      - |     456 B |          NA |
