```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                  | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.329 μs |  0.0959 μs |  0.1435 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  81.009 μs |  1.3890 μs |  2.0360 μs |  7.15 |    0.20 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 761.560 μs | 13.6408 μs | 20.4169 μs | 67.23 |    1.96 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  65.720 μs |  0.2677 μs |  0.4006 μs |  5.80 |    0.08 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  84.355 μs |  1.0712 μs |  1.5363 μs |  7.45 |    0.16 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  77.686 μs |  1.0574 μs |  1.5827 μs |  6.86 |    0.16 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 113.407 μs |  0.5205 μs |  0.7630 μs | 10.01 |    0.14 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.614 μs |  0.0207 μs |  0.0291 μs |  0.32 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
