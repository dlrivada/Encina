```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.514 μs |  2.1120 μs | 0.1158 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  83.849 μs | 19.0456 μs | 1.0440 μs |  7.28 |    0.10 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 784.641 μs | 95.2484 μs | 5.2209 μs | 68.15 |    0.71 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  65.949 μs |  2.5388 μs | 0.1392 μs |  5.73 |    0.05 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  83.830 μs |  8.4656 μs | 0.4640 μs |  7.28 |    0.07 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  80.379 μs |  6.2959 μs | 0.3451 μs |  6.98 |    0.07 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 116.062 μs |  2.3040 μs | 0.1263 μs | 10.08 |    0.09 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.676 μs |  0.6057 μs | 0.0332 μs |  0.32 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
