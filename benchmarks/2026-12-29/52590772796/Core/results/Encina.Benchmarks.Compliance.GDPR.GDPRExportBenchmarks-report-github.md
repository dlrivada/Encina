```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|----------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  26.88 μs |   2.948 μs |  0.162 μs |  1.00 |    0.00 |    2 |  0.1221 |       - |       - |  12.03 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  | 125.80 μs |  26.852 μs |  1.472 μs |  4.68 |    0.05 |    4 |  0.4883 |       - |       - |  55.77 KB |        4.64 |
| &#39;JSON export: 200 activities&#39; | 581.68 μs |  12.870 μs |  0.705 μs | 21.64 |    0.12 |    6 | 54.6875 | 54.6875 | 54.6875 | 219.91 KB |       18.28 |
| &#39;CSV export: 10 activities&#39;   |  14.08 μs |   5.977 μs |  0.328 μs |  0.52 |    0.01 |    1 |  0.6714 |  0.0305 |       - |  54.91 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  64.14 μs |  29.924 μs |  1.640 μs |  2.39 |    0.05 |    3 |  2.8076 |  0.4883 |       - | 232.99 KB |       19.37 |
| &#39;CSV export: 200 activities&#39;  | 392.17 μs | 192.758 μs | 10.566 μs | 14.59 |    0.35 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.48 KB |       75.84 |
