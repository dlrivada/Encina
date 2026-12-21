```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|------------------------------ |----------:|-----------:|----------:|------:|--------:|-----:|--------:|--------:|--------:|----------:|------------:|
| &#39;JSON export: 10 activities&#39;  |  22.40 μs |   0.831 μs |  0.046 μs |  1.00 |    0.00 |    2 |  0.7324 |       - |       - |  12.03 KB |        1.00 |
| &#39;JSON export: 50 activities&#39;  | 111.25 μs |  16.144 μs |  0.885 μs |  4.97 |    0.04 |    4 |  3.2959 |       - |       - |  55.77 KB |        4.64 |
| &#39;JSON export: 200 activities&#39; | 497.69 μs |  45.043 μs |  2.469 μs | 22.22 |    0.10 |    6 | 54.6875 | 54.6875 | 54.6875 | 219.91 KB |       18.28 |
| &#39;CSV export: 10 activities&#39;   |  11.38 μs |   0.725 μs |  0.040 μs |  0.51 |    0.00 |    1 |  3.3569 |  0.2289 |       - |  54.92 KB |        4.56 |
| &#39;CSV export: 50 activities&#39;   |  49.12 μs |  21.548 μs |  1.181 μs |  2.19 |    0.05 |    3 | 14.2212 |  2.8076 |       - | 232.99 KB |       19.37 |
| &#39;CSV export: 200 activities&#39;  | 322.27 μs | 404.348 μs | 22.164 μs | 14.39 |    0.86 |    5 | 49.8047 | 49.8047 | 49.8047 | 912.45 KB |       75.84 |
