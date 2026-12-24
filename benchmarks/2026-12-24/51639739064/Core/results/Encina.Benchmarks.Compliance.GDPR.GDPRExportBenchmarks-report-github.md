```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  31.21 μs |   2.807 μs | 0.154 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.05 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  | 148.79 μs |   5.582 μs | 0.306 μs |  4.77 |    0.02 |    4 |  3.1738 |       - |       - |  55.66 KB |        4.62 |
| &#39;JSON export: 200 activities&#39; | 685.46 μs |  59.556 μs | 3.264 μs | 21.97 |    0.13 |    6 | 54.6875 | 54.6875 | 54.6875 | 219.91 KB |       18.24 |
| &#39;CSV export: 10 activities&#39;   |  13.55 μs |   2.410 μs | 0.132 μs |  0.43 |    0.00 |    1 |  3.3569 |  0.2289 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  63.84 μs |  28.707 μs | 1.574 μs |  2.05 |    0.04 |    3 | 14.1602 |  2.8076 |       - | 232.99 KB |       19.33 |
| &#39;CSV export: 200 activities&#39;  | 373.43 μs | 122.640 μs | 6.722 μs | 11.97 |    0.19 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.69 |
