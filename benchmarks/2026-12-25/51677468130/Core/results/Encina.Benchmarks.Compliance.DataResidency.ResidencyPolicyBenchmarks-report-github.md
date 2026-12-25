```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean        | Error     | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|----------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    17.33 ns |  0.246 ns |  0.337 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,966.45 ns | 34.880 ns | 48.896 ns | 171.22 |    4.28 |    4 | 0.0801 | 0.0267 |    1448 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,991.40 ns | 33.361 ns | 49.933 ns | 172.66 |    4.34 |    4 | 0.0801 | 0.0267 |    1448 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,485.37 ns | 29.377 ns | 43.971 ns | 201.17 |    4.58 |    5 | 0.0877 | 0.0305 |    1568 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   101.12 ns |  0.587 ns |  0.860 ns |   5.84 |    0.12 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   181.23 ns |  0.943 ns |  1.411 ns |  10.46 |    0.21 |    3 | 0.0272 |      - |     456 B |          NA |
