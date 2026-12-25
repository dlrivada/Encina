```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|---------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  19.54 μs |   0.621 μs | 0.034 μs |  1.00 |    0.00 |    2 |  0.1221 |       - |       - |  12.02 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  |  92.97 μs |   7.916 μs | 0.434 μs |  4.76 |    0.02 |    4 |  0.6104 |       - |       - |  55.66 KB |        4.63 |
| &#39;JSON export: 200 activities&#39; | 444.20 μs |   5.950 μs | 0.326 μs | 22.73 |    0.04 |    6 | 55.1758 | 55.1758 | 55.1758 | 219.91 KB |       18.30 |
| &#39;CSV export: 10 activities&#39;   |  10.43 μs |   0.303 μs | 0.017 μs |  0.53 |    0.00 |    1 |  0.6714 |  0.0305 |       - |  54.91 KB |        4.57 |
| &#39;CSV export: 50 activities&#39;   |  48.77 μs |   4.155 μs | 0.228 μs |  2.50 |    0.01 |    3 |  2.8076 |  0.4883 |       - | 232.99 KB |       19.39 |
| &#39;CSV export: 200 activities&#39;  | 269.51 μs | 174.250 μs | 9.551 μs | 13.79 |    0.42 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.48 KB |       75.94 |
