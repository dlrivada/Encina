```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean        | Error      | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |------------:|-----------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Region lookup (baseline)&#39;           |    13.90 ns |   1.119 ns |  0.061 ns |   1.00 |    0.00 |    1 |      - |      - |         - |          NA |
| &#39;Policy: IsAllowed (allowed region)&#39; | 2,751.32 ns | 427.293 ns | 23.421 ns | 197.89 |    1.64 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: IsAllowed (blocked region)&#39; | 2,787.98 ns | 368.888 ns | 20.220 ns | 200.52 |    1.48 |    4 | 0.0153 | 0.0114 |    1384 B |          NA |
| &#39;Policy: GetAllowedRegions&#39;          | 3,412.03 ns | 153.588 ns |  8.419 ns | 245.41 |    1.08 |    5 | 0.0153 | 0.0114 |    1504 B |          NA |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |    95.97 ns |  23.240 ns |  1.274 ns |   6.90 |    0.08 |    2 | 0.0019 |      - |     168 B |          NA |
| &#39;Transfer: third country (DE→US)&#39;    |   172.13 ns |   2.229 ns |  0.122 ns |  12.38 |    0.05 |    3 | 0.0052 |      - |     456 B |          NA |
