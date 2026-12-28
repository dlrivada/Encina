```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-------------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    10.15 ns |     0.500 ns |  0.027 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,561.27 ns |   232.753 ns | 12.758 ns | 252.32 |    1.24 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,574.52 ns |   476.834 ns | 26.137 ns | 253.62 |    2.31 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,017.72 ns | 1,721.975 ns | 94.387 ns | 297.29 |    8.08 |    4 | 0.0877 | 0.0305 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    74.75 ns |    27.777 ns |  1.523 ns |   7.36 |    0.13 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   131.77 ns |    54.407 ns |  2.982 ns |  12.98 |    0.26 |    3 | 0.0272 |      - |     456 B |          NA |
