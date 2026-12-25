```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.49GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                  | Mean       | Error     | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.113 μs | 0.1137 μs |  0.1630 μs |  1.00 |    0.00 |  0.4883 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  76.607 μs | 0.5002 μs |  0.7174 μs |  6.89 |    0.12 |  3.2959 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 728.994 μs | 6.8466 μs | 10.2476 μs | 65.61 |    1.31 | 32.2266 |      - |  812416 B |       65.06 |
| Stream_WithPipelineBehaviors            |  62.835 μs | 0.3822 μs |  0.5602 μs |  5.66 |    0.10 |  1.9531 |      - |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  92.371 μs | 2.1158 μs |  3.1669 μs |  8.31 |    0.30 |  3.9063 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  79.162 μs | 1.1899 μs |  1.7441 μs |  7.12 |    0.19 |  3.2959 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 110.777 μs | 0.3968 μs |  0.5940 μs |  9.97 |    0.15 |  3.9063 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.014 μs | 0.0138 μs |  0.0197 μs |  0.27 |    0.00 |  0.0114 |      - |     352 B |        0.03 |
