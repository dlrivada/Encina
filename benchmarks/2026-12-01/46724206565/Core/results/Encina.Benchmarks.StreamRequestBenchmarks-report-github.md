```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.224 μs |  0.9286 μs | 0.0509 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  82.515 μs | 13.2319 μs | 0.7253 μs |  7.35 |    0.06 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 805.010 μs | 21.2685 μs | 1.1658 μs | 71.72 |    0.30 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  62.667 μs |  4.8039 μs | 0.2633 μs |  5.58 |    0.03 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  87.903 μs | 16.2765 μs | 0.8922 μs |  7.83 |    0.08 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  86.729 μs |  9.2460 μs | 0.5068 μs |  7.73 |    0.05 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 119.330 μs | 16.9886 μs | 0.9312 μs | 10.63 |    0.08 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.824 μs |  1.2671 μs | 0.0695 μs |  0.34 |    0.01 |  0.0229 |      - |     384 B |        0.03 |
