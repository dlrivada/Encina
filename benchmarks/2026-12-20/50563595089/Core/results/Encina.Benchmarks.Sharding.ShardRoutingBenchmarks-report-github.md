```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                           | ShardCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **4.835 μs** | **3.450 μs** | **4.948 μs** | **2.171 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.103 μs | 3.684 μs | 5.400 μs | 1.998 μs |  2.22 |    3.13 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.447 μs | 3.755 μs | 5.620 μs | 1.943 μs |  2.37 |    3.28 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 5.762 μs | 3.476 μs | 5.203 μs | 2.694 μs |  2.51 |    3.14 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 7.147 μs | 3.536 μs | 5.184 μs | 4.513 μs |  3.11 |    3.36 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 5.270 μs | 3.614 μs | 5.183 μs | 2.722 μs |  2.29 |    3.06 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 4.854 μs | 3.233 μs | 4.739 μs | 2.203 μs |  2.11 |    2.80 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 6.742 μs | 4.536 μs | 6.789 μs | 3.057 μs |  2.93 |    3.99 |    3 |     200 B |        1.79 |
|                                  |            |          |          |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **5.476 μs** | **2.882 μs** | **4.314 μs** | **2.711 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 4.455 μs | 2.963 μs | 4.343 μs | 1.805 μs |  1.33 |    1.63 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 4.863 μs | 3.251 μs | 4.662 μs | 2.292 μs |  1.46 |    1.76 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.190 μs | 3.125 μs | 4.580 μs | 3.272 μs |  1.85 |    1.85 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 8.369 μs | 3.294 μs | 4.828 μs | 5.858 μs |  2.51 |    2.13 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.312 μs | 2.840 μs | 4.251 μs | 2.975 μs |  1.59 |    1.68 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 5.784 μs | 3.021 μs | 4.429 μs | 3.204 μs |  1.73 |    1.77 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.943 μs | 3.805 μs | 5.577 μs | 4.674 μs |  2.38 |    2.28 |    3 |     200 B |        1.79 |
