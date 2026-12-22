```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   9.985 μs |  1.0579 μs | 0.0580 μs |  1.00 |    0.00 | 0.1373 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  70.465 μs |  0.6353 μs | 0.0348 μs |  7.06 |    0.04 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 670.714 μs | 31.9428 μs | 1.7509 μs | 67.17 |    0.37 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  50.318 μs |  0.5090 μs | 0.0279 μs |  5.04 |    0.03 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  75.058 μs | 17.8931 μs | 0.9808 μs |  7.52 |    0.09 | 1.0986 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  71.989 μs | 48.2199 μs | 2.6431 μs |  7.21 |    0.23 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 105.848 μs |  7.9651 μs | 0.4366 μs | 10.60 |    0.07 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.110 μs |  0.0683 μs | 0.0037 μs |  0.31 |    0.00 | 0.0038 |     352 B |        0.03 |
