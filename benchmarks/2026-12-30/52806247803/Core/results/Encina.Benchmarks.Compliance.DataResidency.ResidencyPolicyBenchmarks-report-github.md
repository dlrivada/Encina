```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    13.18 ns |     7.842 ns |   0.430 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,819.29 ns |   521.050 ns |  28.561 ns | 214.04 |    6.23 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,999.15 ns |   210.807 ns |  11.555 ns | 227.70 |    6.36 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,705.06 ns | 4,380.527 ns | 240.111 ns | 281.29 |   17.61 |    5 | 0.0153 | 0.0114 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   107.31 ns |    14.830 ns |   0.813 ns |   8.15 |    0.23 |    2 | 0.0019 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   200.41 ns |    23.146 ns |   1.269 ns |  15.22 |    0.43 |    3 | 0.0052 |      - |     456 B |          NA |
