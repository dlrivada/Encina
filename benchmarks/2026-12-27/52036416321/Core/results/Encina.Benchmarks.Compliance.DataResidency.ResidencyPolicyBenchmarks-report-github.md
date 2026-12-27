```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean        | Error     | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|----------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    12.23 ns |  0.101 ns |   0.152 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 3,066.54 ns | 75.809 ns | 113.468 ns | 250.78 |    9.63 |    4 | 0.0801 | 0.0267 |    1448 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 3,098.03 ns | 59.137 ns |  88.514 ns | 253.35 |    7.76 |    4 | 0.0801 | 0.0267 |    1448 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,447.44 ns | 51.184 ns |  76.610 ns | 281.93 |    7.05 |    5 | 0.0877 | 0.0305 |    1568 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    89.26 ns |  1.258 ns |   1.883 ns |   7.30 |    0.18 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   156.33 ns |  1.362 ns |   1.996 ns |  12.78 |    0.22 |    3 | 0.0272 |      - |     456 B |          NA |
