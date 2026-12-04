```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  20.28 μs |   4.022 μs | 0.220 μs |  1.00 |    0.00 |    2 |  0.1221 |       - |       - |  12.03 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  |  94.44 μs |  16.926 μs | 0.928 μs |  4.66 |    0.06 |    4 |  0.6104 |       - |       - |  55.66 KB |        4.63 |
| &#39;JSON export: 200 activities&#39; | 446.33 μs |  16.039 μs | 0.879 μs | 22.01 |    0.21 |    6 | 55.1758 | 55.1758 | 55.1758 | 219.91 KB |       18.28 |
| &#39;CSV export: 10 activities&#39;   |  10.17 μs |   1.004 μs | 0.055 μs |  0.50 |    0.01 |    1 |  0.6714 |  0.0305 |       - |  54.91 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  46.53 μs |   2.846 μs | 0.156 μs |  2.29 |    0.02 |    3 |  2.8076 |  0.4883 |       - | 232.99 KB |       19.37 |
| &#39;CSV export: 200 activities&#39;  | 257.66 μs | 163.868 μs | 8.982 μs | 12.71 |    0.40 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.84 |
