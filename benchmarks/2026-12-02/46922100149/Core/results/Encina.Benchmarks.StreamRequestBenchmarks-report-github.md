```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.402 μs |  0.4431 μs | 0.0243 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  64.355 μs |  8.4051 μs | 0.4607 μs |  7.66 |    0.05 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 604.860 μs | 49.3098 μs | 2.7028 μs | 71.99 |    0.33 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  49.305 μs |  9.4492 μs | 0.5179 μs |  5.87 |    0.06 |  2.9907 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  65.815 μs |  4.6984 μs | 0.2575 μs |  7.83 |    0.03 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  65.948 μs |  9.3751 μs | 0.5139 μs |  7.85 |    0.06 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  88.672 μs | 18.0869 μs | 0.9914 μs | 10.55 |    0.11 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.096 μs |  0.7240 μs | 0.0397 μs |  0.37 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
