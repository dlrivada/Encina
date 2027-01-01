```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  32.55 μs |   3.677 μs | 0.202 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.05 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  | 154.27 μs |  32.827 μs | 1.799 μs |  4.74 |    0.05 |    4 |  3.1738 |       - |       - |  55.66 KB |        4.62 |
| &#39;JSON export: 200 activities&#39; | 708.81 μs |  94.454 μs | 5.177 μs | 21.78 |    0.18 |    6 | 54.6875 | 54.6875 | 54.6875 | 219.91 KB |       18.24 |
| &#39;CSV export: 10 activities&#39;   |  14.10 μs |   3.476 μs | 0.191 μs |  0.43 |    0.01 |    1 |  3.3569 |  0.2289 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  62.75 μs |  25.864 μs | 1.418 μs |  1.93 |    0.04 |    3 | 14.1602 |  2.8076 |       - | 232.99 KB |       19.33 |
| &#39;CSV export: 200 activities&#39;  | 395.89 μs | 143.759 μs | 7.880 μs | 12.16 |    0.22 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.48 KB |       75.70 |
