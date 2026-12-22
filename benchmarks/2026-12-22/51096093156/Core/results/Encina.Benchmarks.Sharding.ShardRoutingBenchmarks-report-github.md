```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.365 μs** | **157.385 μs** |  **8.627 μs** | **3.586 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.310 μs | 148.765 μs |  8.154 μs | 3.206 μs |  1.58 |    1.94 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.878 μs | 171.454 μs |  9.398 μs | 2.735 μs |  1.70 |    2.21 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.576 μs | 157.191 μs |  8.616 μs | 4.007 μs |  1.85 |    2.10 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.994 μs | 158.876 μs |  8.709 μs | 6.072 μs |  2.37 |    2.28 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  8.115 μs | 157.569 μs |  8.637 μs | 3.387 μs |  1.75 |    2.08 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.971 μs | 164.739 μs |  9.030 μs | 4.168 μs |  1.94 |    2.20 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.939 μs | 158.067 μs |  8.664 μs | 5.219 μs |  2.14 |    2.20 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **9.528 μs** | **185.263 μs** | **10.155 μs** | **3.927 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.626 μs | 130.566 μs |  7.157 μs | 2.635 μs |  1.31 |    1.59 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  7.394 μs | 135.085 μs |  7.404 μs | 3.336 μs |  1.47 |    1.68 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.016 μs | 133.904 μs |  7.340 μs | 4.118 μs |  1.59 |    1.71 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.181 μs | 145.714 μs |  7.987 μs | 7.033 μs |  2.22 |    2.02 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.498 μs | 133.946 μs |  7.342 μs | 3.527 μs |  1.49 |    1.67 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.292 μs | 148.646 μs |  8.148 μs | 3.897 μs |  1.65 |    1.86 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 11.545 μs | 210.665 μs | 11.547 μs | 5.039 μs |  2.29 |    2.62 |    4 |     200 B |        1.79 |
