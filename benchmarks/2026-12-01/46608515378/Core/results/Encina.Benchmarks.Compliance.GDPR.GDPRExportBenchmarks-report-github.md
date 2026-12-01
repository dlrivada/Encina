```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.72GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  35.70 μs |  12.894 μs | 0.707 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.03 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  | 167.77 μs |   6.443 μs | 0.353 μs |  4.70 |    0.08 |    4 |  3.1738 |       - |       - |  55.77 KB |        4.64 |
| &#39;JSON export: 200 activities&#39; | 762.36 μs | 100.052 μs | 5.484 μs | 21.36 |    0.39 |    6 | 54.6875 | 54.6875 | 54.6875 | 219.91 KB |       18.28 |
| &#39;CSV export: 10 activities&#39;   |  16.02 μs |   2.050 μs | 0.112 μs |  0.45 |    0.01 |    1 |  3.3569 |  0.2136 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  71.70 μs |  21.028 μs | 1.153 μs |  2.01 |    0.04 |    3 | 14.1602 |  2.8076 |       - | 232.99 KB |       19.37 |
| &#39;CSV export: 200 activities&#39;  | 452.01 μs |  40.954 μs | 2.245 μs | 12.66 |    0.22 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.84 |
