```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **11.247 μs** | **274.785 μs** | **15.062 μs** | **3.021 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 10.196 μs | 232.909 μs | 12.767 μs | 3.515 μs |  2.87 |    4.22 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 12.580 μs | 288.985 μs | 15.840 μs | 4.154 μs |  3.54 |    5.23 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.589 μs | 197.465 μs | 10.824 μs | 2.887 μs |  2.42 |    3.57 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.857 μs | 196.290 μs | 10.759 μs | 3.106 μs |  2.49 |    3.58 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.372 μs** | **134.557 μs** |  **7.376 μs** | **5.057 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 13.205 μs | 255.242 μs | 13.991 μs | 6.797 μs |  2.49 |    2.97 |    3 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 11.021 μs | 118.421 μs |  6.491 μs | 9.497 μs |  2.08 |    1.70 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.897 μs | 123.748 μs |  6.783 μs | 4.712 μs |  1.49 |    1.52 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.064 μs | 132.439 μs |  7.259 μs | 5.665 μs |  1.71 |    1.67 |    1 |      64 B |        1.14 |
