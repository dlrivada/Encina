```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.05 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.800 μs |  0.3359 μs | 0.0184 μs |  1.00 |    0.00 | 0.1373 |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  56.560 μs |  5.8156 μs | 0.3188 μs |  7.25 |    0.04 | 0.9766 |   85400 B |        6.74 |
| Stream_LargeDataset_1000Items           | 539.887 μs | 13.7344 μs | 0.7528 μs | 69.21 |    0.16 | 8.7891 |  812602 B |       64.09 |
| Stream_WithPipelineBehaviors            |  39.509 μs |  0.8451 μs | 0.0463 μs |  5.07 |    0.01 | 0.5493 |   50312 B |        3.97 |
| Stream_MaterializeToList_100Items       |  59.107 μs |  3.0958 μs | 0.1697 μs |  7.58 |    0.02 | 1.0986 |   94432 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  56.335 μs |  3.3716 μs | 0.1848 μs |  7.22 |    0.03 | 0.9766 |   85400 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  83.099 μs |  1.6415 μs | 0.0900 μs | 10.65 |    0.02 | 1.0986 |  100864 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   2.503 μs |  0.1500 μs | 0.0082 μs |  0.32 |    0.00 | 0.0038 |     384 B |        0.03 |
