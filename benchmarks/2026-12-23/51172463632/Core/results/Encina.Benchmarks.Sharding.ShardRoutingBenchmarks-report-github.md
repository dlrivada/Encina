```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.117 μs** | **142.770 μs** |  **7.826 μs** | **2.217 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.079 μs | 131.338 μs |  7.199 μs | 1.022 μs |  2.56 |    4.43 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.360 μs | 128.835 μs |  7.062 μs | 3.113 μs |  3.20 |    4.63 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  6.781 μs | 138.502 μs |  7.592 μs | 2.787 μs |  3.41 |    4.97 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.955 μs | 142.691 μs |  7.821 μs | 4.558 μs |  4.51 |    5.59 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  6.794 μs | 141.003 μs |  7.729 μs | 2.847 μs |  3.42 |    5.03 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  5.985 μs | 143.332 μs |  7.857 μs | 1.720 μs |  3.01 |    4.92 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 14.465 μs | 332.281 μs | 18.213 μs | 4.426 μs |  7.28 |   11.53 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.638 μs** | **107.105 μs** |  **5.871 μs** | **3.743 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  4.271 μs |  82.620 μs |  4.529 μs | 1.862 μs |  1.00 |    1.16 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  5.371 μs | 106.264 μs |  5.825 μs | 2.316 μs |  1.26 |    1.49 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.722 μs | 101.103 μs |  5.542 μs | 5.427 μs |  1.81 |    1.59 |    5 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.348 μs | 115.056 μs |  6.307 μs | 6.296 μs |  2.19 |    1.86 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  5.675 μs |  97.988 μs |  5.371 μs | 2.946 μs |  1.33 |    1.41 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.538 μs | 147.140 μs |  8.065 μs | 4.531 μs |  2.00 |    2.13 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.208 μs | 129.113 μs |  7.077 μs | 5.753 μs |  2.15 |    1.98 |    6 |     200 B |        1.79 |
