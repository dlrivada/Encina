```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.282 μs |   1.2487 μs |  0.0684 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  80.147 μs |   5.8057 μs |  0.3182 μs |  7.10 |    0.04 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 780.400 μs | 417.8572 μs | 22.9042 μs | 69.18 |    1.80 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  65.472 μs |   6.9444 μs |  0.3806 μs |  5.80 |    0.04 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  83.118 μs |   5.6569 μs |  0.3101 μs |  7.37 |    0.05 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  79.241 μs |   7.7867 μs |  0.4268 μs |  7.02 |    0.05 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 112.510 μs |  12.2727 μs |  0.6727 μs |  9.97 |    0.07 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.854 μs |   0.4406 μs |  0.0242 μs |  0.34 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
