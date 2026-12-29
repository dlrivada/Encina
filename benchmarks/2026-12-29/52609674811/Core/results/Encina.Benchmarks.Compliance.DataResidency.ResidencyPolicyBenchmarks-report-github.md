```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-------------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    17.98 ns |     8.277 ns |  0.454 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 3,862.00 ns |   614.846 ns | 33.702 ns | 214.93 |    4.98 |    4 | 0.0153 | 0.0076 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 3,827.62 ns | 1,029.300 ns | 56.419 ns | 213.02 |    5.40 |    4 | 0.0153 | 0.0076 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 4,517.14 ns | 1,480.785 ns | 81.167 ns | 251.39 |    6.76 |    4 | 0.0153 | 0.0076 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   129.82 ns |    27.749 ns |  1.521 ns |   7.22 |    0.17 |    2 | 0.0019 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   241.05 ns |     5.711 ns |  0.313 ns |  13.42 |    0.29 |    3 | 0.0052 |      - |     456 B |          NA |
