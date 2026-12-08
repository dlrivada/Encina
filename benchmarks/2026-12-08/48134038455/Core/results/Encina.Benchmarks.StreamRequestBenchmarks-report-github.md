```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.399 μs |   5.0263 μs | 0.2755 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  78.560 μs |   0.6753 μs | 0.0370 μs |  6.89 |    0.14 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 769.853 μs | 133.2696 μs | 7.3050 μs | 67.56 |    1.51 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  67.701 μs |   4.9408 μs | 0.2708 μs |  5.94 |    0.13 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  79.573 μs |   8.3409 μs | 0.4572 μs |  6.98 |    0.15 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  79.248 μs |   4.6186 μs | 0.2532 μs |  6.95 |    0.15 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 112.278 μs |  22.0503 μs | 1.2087 μs |  9.85 |    0.23 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.580 μs |   0.1623 μs | 0.0089 μs |  0.31 |    0.01 |  0.0229 |      - |     384 B |        0.03 |
