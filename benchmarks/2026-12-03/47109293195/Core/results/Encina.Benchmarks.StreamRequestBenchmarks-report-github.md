```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.931 μs |  0.9558 μs | 0.0524 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  64.234 μs |  4.4368 μs | 0.2432 μs |  7.19 |    0.04 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 630.066 μs |  5.3251 μs | 0.2919 μs | 70.55 |    0.36 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  51.796 μs |  5.1582 μs | 0.2827 μs |  5.80 |    0.04 |  2.9907 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  68.884 μs |  8.5777 μs | 0.4702 μs |  7.71 |    0.06 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  63.819 μs | 14.6507 μs | 0.8031 μs |  7.15 |    0.09 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  97.214 μs | 60.6106 μs | 3.3223 μs | 10.89 |    0.33 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.056 μs |  0.7416 μs | 0.0406 μs |  0.34 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
