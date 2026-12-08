```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|----------:|----------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  20.42 μs |  38.31 μs |  2.100 μs |  1.00 |    0.00 |    2 |  0.1221 |       - |       - |  12.05 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  |  94.62 μs | 122.60 μs |  6.720 μs |  4.67 |    0.49 |    4 |  0.6104 |       - |       - |  55.77 KB |        4.63 |
| &#39;JSON export: 200 activities&#39; | 418.57 μs |  47.67 μs |  2.613 μs | 20.64 |    1.74 |    6 | 55.1758 | 55.1758 | 55.1758 | 219.91 KB |       18.24 |
| &#39;CSV export: 10 activities&#39;   |  12.58 μs |  13.49 μs |  0.740 μs |  0.62 |    0.06 |    1 |  0.6714 |  0.0305 |       - |  54.91 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  57.28 μs |  35.16 μs |  1.927 μs |  2.82 |    0.25 |    3 |  2.8076 |  0.4883 |       - | 232.99 KB |       19.33 |
| &#39;CSV export: 200 activities&#39;  | 285.55 μs | 383.77 μs | 21.036 μs | 14.08 |    1.49 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.69 |
