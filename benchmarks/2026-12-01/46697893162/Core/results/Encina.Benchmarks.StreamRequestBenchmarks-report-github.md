```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.653 μs |  0.5469 μs | 0.0300 μs |  1.00 |    0.00 | 0.1373 |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  54.927 μs |  2.6566 μs | 0.1456 μs |  7.18 |    0.03 | 0.9766 |   85400 B |        6.74 |
| Stream_LargeDataset_1000Items           | 531.727 μs | 16.9272 μs | 0.9278 μs | 69.48 |    0.26 | 8.7891 |  812602 B |       64.09 |
| Stream_WithPipelineBehaviors            |  39.561 μs |  5.7604 μs | 0.3157 μs |  5.17 |    0.04 | 0.5493 |   50312 B |        3.97 |
| Stream_MaterializeToList_100Items       |  56.477 μs |  8.9374 μs | 0.4899 μs |  7.38 |    0.06 | 1.0986 |   94432 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  55.062 μs |  3.8368 μs | 0.2103 μs |  7.19 |    0.03 | 0.9766 |   85400 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  82.148 μs | 10.1050 μs | 0.5539 μs | 10.73 |    0.07 | 1.0986 |  100864 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   2.491 μs |  0.3357 μs | 0.0184 μs |  0.33 |    0.00 | 0.0038 |     384 B |        0.03 |
