```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.360 μs |   1.481 μs |  0.0812 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  79.122 μs |  17.524 μs |  0.9606 μs |  6.97 |    0.09 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 770.193 μs | 255.711 μs | 14.0164 μs | 67.80 |    1.15 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  66.306 μs |   4.689 μs |  0.2570 μs |  5.84 |    0.04 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  88.770 μs |  25.744 μs |  1.4111 μs |  7.81 |    0.12 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  78.141 μs |   7.294 μs |  0.3998 μs |  6.88 |    0.05 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 115.827 μs |  25.483 μs |  1.3968 μs | 10.20 |    0.12 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.719 μs |   1.140 μs |  0.0625 μs |  0.33 |    0.01 |  0.0229 |      - |     384 B |        0.03 |
