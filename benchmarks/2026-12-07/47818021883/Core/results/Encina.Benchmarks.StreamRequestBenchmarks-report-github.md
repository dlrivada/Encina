```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.11 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.705 μs |  0.4820 μs | 0.0264 μs |  1.00 |    0.00 | 0.1373 |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  56.007 μs |  2.4161 μs | 0.1324 μs |  7.27 |    0.03 | 0.9766 |   85400 B |        6.74 |
| Stream_LargeDataset_1000Items           | 537.935 μs | 23.3490 μs | 1.2798 μs | 69.81 |    0.25 | 8.7891 |  812602 B |       64.09 |
| Stream_WithPipelineBehaviors            |  38.991 μs |  2.9451 μs | 0.1614 μs |  5.06 |    0.02 | 0.5493 |   50312 B |        3.97 |
| Stream_MaterializeToList_100Items       |  60.536 μs | 20.3654 μs | 1.1163 μs |  7.86 |    0.13 | 1.0986 |   94432 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  56.055 μs |  6.6985 μs | 0.3672 μs |  7.27 |    0.05 | 0.9766 |   85400 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  81.216 μs |  3.5211 μs | 0.1930 μs | 10.54 |    0.04 | 1.0986 |  100864 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   2.494 μs |  0.1678 μs | 0.0092 μs |  0.32 |    0.00 | 0.0038 |     384 B |        0.03 |
