```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    22.21 ns |   1.377 ns |  0.075 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 3,965.10 ns | 337.740 ns | 18.513 ns | 178.49 |    0.89 |    4 | 0.0763 | 0.0229 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 3,965.11 ns | 298.260 ns | 16.349 ns | 178.49 |    0.83 |    4 | 0.0763 | 0.0229 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 4,575.79 ns | 606.088 ns | 33.222 ns | 205.98 |    1.43 |    4 | 0.0839 | 0.0305 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   131.41 ns |  24.641 ns |  1.351 ns |   5.92 |    0.06 |    2 | 0.0100 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   242.57 ns |   6.485 ns |  0.355 ns |  10.92 |    0.04 |    3 | 0.0272 |      - |     456 B |          NA |
