```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   130.47 ns |     3.958 ns |   0.217 ns |  0.90 |    0.01 |    2 | 0.0036 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    95.71 ns |     9.019 ns |   0.494 ns |  0.66 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,819.29 ns |    52.302 ns |   2.867 ns | 19.49 |    0.11 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,632.40 ns | 2,998.908 ns | 164.380 ns | 18.20 |    0.99 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   144.64 ns |    16.838 ns |   0.923 ns |  1.00 |    0.00 |    2 | 0.0038 |      - |     336 B |        1.00 |
