```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.03 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  21.13 μs |  1.346 μs | 0.074 μs |  1.00 |    0.00 |    2 |  0.1221 |       - |       - |  12.05 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  |  99.78 μs |  4.997 μs | 0.274 μs |  4.72 |    0.02 |    4 |  0.6104 |       - |       - |  55.66 KB |        4.62 |
| &#39;JSON export: 200 activities&#39; | 446.64 μs | 26.716 μs | 1.464 μs | 21.14 |    0.09 |    6 | 55.1758 | 55.1758 | 55.1758 | 219.91 KB |       18.24 |
| &#39;CSV export: 10 activities&#39;   |  12.57 μs |  5.664 μs | 0.310 μs |  0.60 |    0.01 |    1 |  0.6714 |  0.0305 |       - |  54.91 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  57.32 μs |  6.723 μs | 0.369 μs |  2.71 |    0.02 |    3 |  2.8076 |  0.4883 |       - | 232.99 KB |       19.33 |
| &#39;CSV export: 200 activities&#39;  | 274.61 μs | 33.376 μs | 1.829 μs | 13.00 |    0.08 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.69 |
