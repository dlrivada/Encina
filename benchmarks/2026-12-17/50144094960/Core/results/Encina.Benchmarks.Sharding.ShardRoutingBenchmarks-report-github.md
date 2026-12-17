```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.480 μs** | **161.719 μs** |  **8.864 μs** | **1.383 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.268 μs | 139.932 μs |  7.670 μs | 1.042 μs |  2.68 |    4.37 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.622 μs | 147.566 μs |  8.089 μs | 1.322 μs |  2.86 |    4.61 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 6.396 μs | 153.520 μs |  8.415 μs | 2.203 μs |  3.26 |    4.88 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.590 μs | 162.147 μs |  8.888 μs | 4.196 μs |  4.38 |    5.45 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 8.593 μs | 235.153 μs | 12.890 μs | 1.292 μs |  4.38 |    7.30 |    7 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 6.296 μs | 156.268 μs |  8.566 μs | 2.063 μs |  3.21 |    4.93 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 7.825 μs | 188.916 μs | 10.355 μs | 2.324 μs |  3.99 |    6.00 |    5 |     200 B |        1.79 |
|                                  |            |          |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **5.321 μs** | **117.834 μs** |  **6.459 μs** | **1.933 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 5.816 μs | 115.572 μs |  6.335 μs | 2.845 μs |  2.69 |    3.51 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.285 μs | 121.913 μs |  6.682 μs | 2.043 μs |  2.45 |    3.58 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.042 μs | 119.577 μs |  6.554 μs | 2.954 μs |  2.80 |    3.64 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 6.753 μs |  97.356 μs |  5.336 μs | 3.916 μs |  3.13 |    3.30 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.605 μs | 122.681 μs |  6.725 μs | 1.773 μs |  2.59 |    3.64 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 9.721 μs | 254.695 μs | 13.961 μs | 2.223 μs |  4.50 |    7.29 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.118 μs | 148.205 μs |  8.124 μs | 3.125 μs |  3.29 |    4.45 |    4 |     200 B |        1.79 |
