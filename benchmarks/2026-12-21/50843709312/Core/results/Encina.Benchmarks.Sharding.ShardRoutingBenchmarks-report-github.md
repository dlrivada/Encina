```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.516 μs** | **154.742 μs** |  **8.482 μs** | **3.009 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.092 μs | 149.970 μs |  8.220 μs | 1.543 μs |  1.70 |    2.53 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.013 μs | 143.946 μs |  7.890 μs | 3.184 μs |  1.96 |    2.52 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.918 μs | 182.633 μs | 10.011 μs | 4.165 μs |  2.77 |    3.29 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.302 μs | 154.424 μs |  8.465 μs | 4.901 μs |  2.59 |    2.86 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.428 μs | 157.572 μs |  8.637 μs | 2.868 μs |  2.07 |    2.74 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.098 μs | 140.718 μs |  7.713 μs | 5.322 μs |  2.26 |    2.57 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 13.499 μs | 279.067 μs | 15.297 μs | 4.952 μs |  3.77 |    4.88 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.834 μs** | **107.748 μs** |  **5.906 μs** | **3.966 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 12.372 μs | 335.799 μs | 18.406 μs | 2.137 μs |  2.76 |    4.25 |    4 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  7.293 μs |  87.978 μs |  4.822 μs | 4.772 μs |  1.63 |    1.36 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  9.969 μs | 102.710 μs |  5.630 μs | 7.049 μs |  2.22 |    1.70 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.925 μs | 115.285 μs |  6.319 μs | 6.699 μs |  2.21 |    1.81 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  5.660 μs |  87.985 μs |  4.823 μs | 3.578 μs |  1.26 |    1.24 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  6.364 μs |  95.267 μs |  5.222 μs | 3.876 μs |  1.42 |    1.36 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.470 μs | 108.743 μs |  5.961 μs | 7.140 μs |  2.11 |    1.71 |    3 |     200 B |        1.79 |
