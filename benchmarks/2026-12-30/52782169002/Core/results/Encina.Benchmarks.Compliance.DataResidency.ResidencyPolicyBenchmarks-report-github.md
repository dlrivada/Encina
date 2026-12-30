```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    10.06 ns |   1.832 ns |  0.100 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,488.28 ns | 648.182 ns | 35.529 ns | 247.46 |    3.73 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,581.85 ns | 427.896 ns | 23.454 ns | 256.77 |    2.99 |    4 | 0.0801 | 0.0267 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 2,879.33 ns | 239.000 ns | 13.100 ns | 286.35 |    2.71 |    4 | 0.0877 | 0.0305 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    74.28 ns |  10.093 ns |  0.553 ns |   7.39 |    0.08 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   133.90 ns |  11.097 ns |  0.608 ns |  13.32 |    0.13 |    3 | 0.0272 |      - |     456 B |          NA |
