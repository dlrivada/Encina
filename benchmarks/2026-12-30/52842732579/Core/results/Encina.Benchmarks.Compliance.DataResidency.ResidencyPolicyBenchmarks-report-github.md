```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |     9.724 ns |   0.3196 ns |  0.0175 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,211.798 ns | 263.6232 ns | 14.4501 ns | 227.47 |    1.33 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,231.353 ns | 338.1776 ns | 18.5367 ns | 229.48 |    1.69 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 2,552.127 ns | 732.5605 ns | 40.1541 ns | 262.47 |    3.60 |    4 | 0.0877 | 0.0305 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    65.344 ns |   9.5654 ns |  0.5243 ns |   6.72 |    0.05 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   119.071 ns |  16.1936 ns |  0.8876 ns |  12.25 |    0.08 |    3 | 0.0272 |      - |     456 B |          NA |
