```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   125.79 ns |     5.618 ns |   0.308 ns |  1.02 |    0.01 |    2 | 0.0036 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    90.14 ns |     7.235 ns |   0.397 ns |  0.73 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,608.86 ns |   107.203 ns |   5.876 ns | 21.17 |    0.29 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,479.72 ns | 2,400.037 ns | 131.554 ns | 20.12 |    0.96 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |   123.24 ns |    35.600 ns |   1.951 ns |  1.00 |    0.00 |    2 | 0.0038 |      - |     336 B |        1.00 |
