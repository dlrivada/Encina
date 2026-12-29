```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    17.45 ns |   0.528 ns |  0.029 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 4,391.95 ns | 308.976 ns | 16.936 ns | 251.75 |    0.92 |    4 | 0.0534 | 0.0229 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 4,396.20 ns | 762.666 ns | 41.804 ns | 251.99 |    2.11 |    4 | 0.0534 | 0.0229 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 5,022.07 ns | 371.440 ns | 20.360 ns | 287.87 |    1.09 |    4 | 0.0534 | 0.0229 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   137.83 ns |   4.260 ns |  0.233 ns |   7.90 |    0.02 |    2 | 0.0067 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   271.77 ns |   6.554 ns |  0.359 ns |  15.58 |    0.03 |    3 | 0.0181 |      - |     456 B |          NA |
