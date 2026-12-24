```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |     9.732 ns |   0.6084 ns |  0.0333 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,454.124 ns | 736.8129 ns | 40.3872 ns | 252.17 |    3.67 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,424.874 ns | 978.3651 ns | 53.6275 ns | 249.17 |    4.83 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 2,730.111 ns | 234.4332 ns | 12.8501 ns | 280.53 |    1.42 |    4 | 0.0877 | 0.0305 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    70.426 ns |  15.9643 ns |  0.8751 ns |   7.24 |    0.08 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   121.773 ns |  16.8313 ns |  0.9226 ns |  12.51 |    0.09 |    3 | 0.0272 |      - |     456 B |          NA |
