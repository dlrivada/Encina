```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.116 μs |  1.0136 μs | 0.0556 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  77.552 μs |  7.1236 μs | 0.3905 μs |  6.98 |    0.04 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 939.481 μs | 94.1555 μs | 5.1610 μs | 84.52 |    0.54 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  67.503 μs |  6.9131 μs | 0.3789 μs |  6.07 |    0.04 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  82.869 μs |  5.2092 μs | 0.2855 μs |  7.45 |    0.04 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  77.177 μs | 13.3607 μs | 0.7323 μs |  6.94 |    0.06 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 115.205 μs | 16.5314 μs | 0.9061 μs | 10.36 |    0.08 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.586 μs |  0.1630 μs | 0.0089 μs |  0.32 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
