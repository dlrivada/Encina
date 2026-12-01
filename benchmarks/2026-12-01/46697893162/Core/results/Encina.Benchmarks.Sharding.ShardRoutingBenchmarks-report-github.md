```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.603 μs** | **137.157 μs** |  **7.518 μs** | **2.383 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.739 μs | 132.155 μs |  7.244 μs | 1.723 μs |  1.82 |    2.53 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.276 μs | 137.133 μs |  7.517 μs | 2.153 μs |  1.99 |    2.65 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.480 μs | 177.119 μs |  9.708 μs | 3.465 μs |  2.69 |    3.46 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 13.841 μs | 313.299 μs | 17.173 μs | 4.477 μs |  4.39 |    6.02 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  6.967 μs | 141.223 μs |  7.741 μs | 3.044 μs |  2.21 |    2.78 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  6.476 μs | 137.877 μs |  7.558 μs | 2.113 μs |  2.05 |    2.68 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 11.347 μs | 233.679 μs | 12.809 μs | 4.597 μs |  3.60 |    4.58 |    4 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.586 μs** | **106.266 μs** |  **5.825 μs** | **3.375 μs** |  **1.00** |    **0.00** |    **4** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.942 μs | 137.825 μs |  7.555 μs | 1.803 μs |  1.38 |    1.83 |    2 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.405 μs | 103.584 μs |  5.678 μs | 2.304 μs |  1.26 |    1.42 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  8.319 μs | 159.882 μs |  8.764 μs | 3.365 μs |  1.93 |    2.19 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.428 μs | 115.678 μs |  6.341 μs | 5.959 μs |  2.19 |    1.80 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.046 μs | 108.474 μs |  5.946 μs | 2.744 μs |  1.40 |    1.51 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  6.757 μs | 111.313 μs |  6.101 μs | 3.715 μs |  1.57 |    1.58 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  7.351 μs | 102.733 μs |  5.631 μs | 4.767 μs |  1.71 |    1.53 |    4 |     144 B |        2.57 |
