```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean         | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |     9.830 ns |     1.966 ns |  0.1077 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,308.001 ns | 1,479.355 ns | 81.0884 ns | 234.81 |    7.48 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,296.990 ns |   382.893 ns | 20.9877 ns | 233.69 |    2.88 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 2,652.482 ns |   438.899 ns | 24.0575 ns | 269.86 |    3.31 |    4 | 0.0877 | 0.0305 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    74.557 ns |     5.811 ns |  0.3185 ns |   7.59 |    0.08 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   115.548 ns |     5.095 ns |  0.2793 ns |  11.76 |    0.11 |    3 | 0.0272 |      - |     456 B |          NA |
