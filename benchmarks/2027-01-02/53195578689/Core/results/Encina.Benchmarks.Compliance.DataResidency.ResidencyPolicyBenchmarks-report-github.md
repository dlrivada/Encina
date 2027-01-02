```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    13.96 ns |   0.332 ns |  0.018 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,658.65 ns | 697.905 ns | 38.255 ns | 190.43 |    2.38 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,668.76 ns | 167.035 ns |  9.156 ns | 191.15 |    0.61 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,303.15 ns | 895.415 ns | 49.081 ns | 236.59 |    3.06 |    5 | 0.0153 | 0.0114 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    92.88 ns |  27.206 ns |  1.491 ns |   6.65 |    0.09 |    2 | 0.0019 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   172.16 ns |  98.880 ns |  5.420 ns |  12.33 |    0.34 |    3 | 0.0052 |      - |     456 B |          NA |
