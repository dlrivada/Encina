```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  22.48 μs |   0.310 μs | 0.017 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.03 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  | 106.29 μs |   5.113 μs | 0.280 μs |  4.73 |    0.01 |    4 |  3.2959 |       - |       - |  55.77 KB |        4.64 |
| &#39;JSON export: 200 activities&#39; | 524.07 μs | 170.442 μs | 9.342 μs | 23.31 |    0.36 |    6 | 54.6875 | 54.6875 | 54.6875 | 219.91 KB |       18.28 |
| &#39;CSV export: 10 activities&#39;   |  12.61 μs |   6.800 μs | 0.373 μs |  0.56 |    0.01 |    1 |  3.3569 |  0.2289 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  55.01 μs |  20.672 μs | 1.133 μs |  2.45 |    0.04 |    3 | 14.2212 |  2.8076 |       - | 232.99 KB |       19.37 |
| &#39;CSV export: 200 activities&#39;  | 400.61 μs | 108.494 μs | 5.947 μs | 17.82 |    0.23 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.84 |
