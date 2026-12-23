```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.030 μs |  0.2118 μs | 0.0116 μs |  1.00 |    0.00 | 0.1450 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  50.330 μs |  0.6626 μs | 0.0363 μs |  7.16 |    0.01 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 489.029 μs | 18.9710 μs | 1.0399 μs | 69.56 |    0.16 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  36.272 μs |  4.7466 μs | 0.2602 μs |  5.16 |    0.03 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  54.028 μs |  9.2554 μs | 0.5073 μs |  7.68 |    0.06 | 1.1597 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  49.733 μs |  2.5219 μs | 0.1382 μs |  7.07 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  77.028 μs |  7.2453 μs | 0.3971 μs | 10.96 |    0.05 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.384 μs |  0.0524 μs | 0.0029 μs |  0.34 |    0.00 | 0.0038 |     352 B |        0.03 |
