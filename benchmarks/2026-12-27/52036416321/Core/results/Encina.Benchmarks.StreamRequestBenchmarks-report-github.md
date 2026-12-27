```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                  | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.281 μs | 0.0251 μs | 0.0351 μs |   8.276 μs |  1.00 |    0.00 | 0.1373 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  59.737 μs | 0.9345 μs | 1.3402 μs |  59.070 μs |  7.21 |    0.16 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 564.704 μs | 3.6003 μs | 5.2773 μs | 567.375 μs | 68.20 |    0.69 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  41.806 μs | 0.3606 μs | 0.5286 μs |  41.928 μs |  5.05 |    0.07 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  64.437 μs | 0.3696 μs | 0.5301 μs |  64.635 μs |  7.78 |    0.07 | 1.0986 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  59.201 μs | 0.2082 μs | 0.2918 μs |  59.190 μs |  7.15 |    0.05 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  88.283 μs | 0.3320 μs | 0.4762 μs |  88.304 μs | 10.66 |    0.07 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.801 μs | 0.0567 μs | 0.0796 μs |   2.751 μs |  0.34 |    0.01 | 0.0038 |     352 B |        0.03 |
