```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-------------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    16.38 ns |     5.242 ns |  0.287 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 3,124.22 ns |   917.636 ns | 50.299 ns | 190.72 |    3.93 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 3,150.91 ns | 1,114.279 ns | 61.077 ns | 192.35 |    4.35 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,987.00 ns |   773.170 ns | 42.380 ns | 243.38 |    4.32 |    5 | 0.0153 | 0.0076 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   111.85 ns |     5.088 ns |  0.279 ns |   6.83 |    0.10 |    2 | 0.0019 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   199.24 ns |    73.598 ns |  4.034 ns |  12.16 |    0.28 |    3 | 0.0052 |      - |     456 B |          NA |
