```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    89.17 ns |    21.117 ns |  1.157 ns |  0.90 |    0.01 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    70.88 ns |     4.843 ns |  0.265 ns |  0.71 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 1,996.55 ns |   254.176 ns | 13.932 ns | 20.05 |    0.14 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,710.49 ns | 1,451.363 ns | 79.554 ns | 27.22 |    0.70 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    99.57 ns |     7.821 ns |  0.429 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
