```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.721 μs |  1.5186 μs | 0.0832 μs |  1.00 |    0.00 | 0.1373 |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  56.196 μs |  0.2660 μs | 0.0146 μs |  7.28 |    0.07 | 0.9766 |   85400 B |        6.74 |
| Stream_LargeDataset_1000Items           | 538.674 μs | 24.4243 μs | 1.3388 μs | 69.77 |    0.66 | 8.7891 |  812602 B |       64.09 |
| Stream_WithPipelineBehaviors            |  39.839 μs |  2.3727 μs | 0.1301 μs |  5.16 |    0.05 | 0.5493 |   50312 B |        3.97 |
| Stream_MaterializeToList_100Items       |  58.461 μs |  2.7705 μs | 0.1519 μs |  7.57 |    0.07 | 1.0986 |   94432 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  55.887 μs |  1.5144 μs | 0.0830 μs |  7.24 |    0.07 | 0.9766 |   85400 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  83.491 μs |  2.9996 μs | 0.1644 μs | 10.81 |    0.10 | 1.0986 |  100864 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   2.494 μs |  0.0708 μs | 0.0039 μs |  0.32 |    0.00 | 0.0038 |     384 B |        0.03 |
