```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.42GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  15.642 μs |  2.6132 μs | 0.1432 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.03 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  |  72.067 μs | 46.5177 μs | 2.5498 μs |  4.61 |    0.15 |    4 |  3.2959 |       - |       - |  55.77 KB |        4.64 |
| &#39;JSON export: 200 activities&#39; | 357.315 μs | 58.8370 μs | 3.2251 μs | 22.84 |    0.25 |    6 | 55.1758 | 55.1758 | 55.1758 | 219.91 KB |       18.28 |
| &#39;CSV export: 10 activities&#39;   |   7.211 μs |  0.7225 μs | 0.0396 μs |  0.46 |    0.00 |    1 |  3.3569 |  0.2365 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  32.731 μs |  2.2214 μs | 0.1218 μs |  2.09 |    0.02 |    3 | 14.2212 |  2.8076 |       - | 232.99 KB |       19.37 |
| &#39;CSV export: 200 activities&#39;  | 243.552 μs | 54.7243 μs | 2.9996 μs | 15.57 |    0.21 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.48 KB |       75.84 |
