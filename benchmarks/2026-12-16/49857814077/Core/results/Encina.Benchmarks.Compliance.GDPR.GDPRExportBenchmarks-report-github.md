```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean       | Error      | StdDev     | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |-----------:|-----------:|-----------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  16.966 μs |  10.800 μs |  0.5920 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.05 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  |  77.200 μs |   3.127 μs |  0.1714 μs |  4.55 |    0.14 |    4 |  3.2959 |       - |       - |  55.77 KB |        4.63 |
| &#39;JSON export: 200 activities&#39; | 374.620 μs |  85.853 μs |  4.7059 μs | 22.10 |    0.72 |    6 | 55.1758 | 55.1758 | 55.1758 | 219.91 KB |       18.24 |
| &#39;CSV export: 10 activities&#39;   |   8.124 μs |  12.491 μs |  0.6847 μs |  0.48 |    0.04 |    1 |  3.3569 |  0.2289 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  34.391 μs |  19.857 μs |  1.0884 μs |  2.03 |    0.08 |    3 | 14.2212 |  2.8076 |       - | 232.99 KB |       19.33 |
| &#39;CSV export: 200 activities&#39;  | 243.546 μs | 315.458 μs | 17.2913 μs | 14.37 |    0.99 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.69 |
