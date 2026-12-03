```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.537 μs |  0.8015 μs | 0.0439 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  80.970 μs | 15.4918 μs | 0.8492 μs |  7.02 |    0.07 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 796.426 μs | 56.6526 μs | 3.1053 μs | 69.04 |    0.33 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  69.123 μs |  4.6451 μs | 0.2546 μs |  5.99 |    0.03 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  82.599 μs |  5.0425 μs | 0.2764 μs |  7.16 |    0.03 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  81.837 μs |  2.0164 μs | 0.1105 μs |  7.09 |    0.02 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 116.749 μs |  6.7689 μs | 0.3710 μs | 10.12 |    0.04 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.915 μs |  0.2370 μs | 0.0130 μs |  0.34 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
