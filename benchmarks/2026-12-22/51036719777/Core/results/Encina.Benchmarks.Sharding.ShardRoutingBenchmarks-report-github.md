```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **13.734 μs** | **380.083 μs** | **20.834 μs** | **2.084 μs** |  **1.00** |    **0.00** |    **5** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  8.323 μs | 225.871 μs | 12.381 μs | 1.473 μs |  3.49 |    6.12 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.577 μs | 173.053 μs |  9.486 μs | 1.312 μs |  2.76 |    4.71 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  7.347 μs | 164.304 μs |  9.006 μs | 2.854 μs |  3.08 |    4.64 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.394 μs | 188.381 μs | 10.326 μs | 4.116 μs |  3.94 |    5.48 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.425 μs | 181.621 μs |  9.955 μs | 2.304 μs |  3.11 |    5.02 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  9.394 μs | 244.042 μs | 13.377 μs | 1.943 μs |  3.94 |    6.66 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  8.836 μs | 205.647 μs | 11.272 μs | 3.224 μs |  3.70 |    5.75 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.635 μs** | **179.861 μs** |  **9.859 μs** | **2.353 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.875 μs | 197.570 μs | 10.829 μs | 2.033 μs |  2.96 |    4.68 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  5.735 μs | 131.448 μs |  7.205 μs | 2.244 μs |  2.15 |    3.17 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  6.143 μs | 146.510 μs |  8.031 μs | 1.933 μs |  2.31 |    3.51 |    1 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 13.828 μs | 199.336 μs | 10.926 μs | 8.653 μs |  5.19 |    5.57 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.384 μs | 140.293 μs |  7.690 μs | 3.866 μs |  2.77 |    3.55 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.295 μs | 151.184 μs |  8.287 μs | 2.844 μs |  2.74 |    3.74 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.024 μs | 184.181 μs | 10.096 μs | 3.626 μs |  3.39 |    4.57 |    4 |     200 B |        1.79 |
