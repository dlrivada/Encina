```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.93GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error         | StdDev        | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|--------------:|--------------:|---------:|--------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       974.99 ns |     80.712 ns |     86.361 ns |     1.01 |    0.12 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        48.85 ns |      0.399 ns |      0.460 ns |     0.05 |    0.00 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        20.37 ns |      0.117 ns |      0.134 ns |     0.02 |    0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,314,487.11 ns | 31,052.500 ns | 35,760.105 ns | 5,488.82 |  444.61 |      - |  209640 B |    1,455.83 |
|             |            |                |             |             |                 |               |               |          |         |        |           |             |
| Add         | MediumRun  | 15             | 2           | 10          |       819.89 ns |     35.624 ns |     51.091 ns |     1.00 |    0.09 |      - |     144 B |        1.00 |
| Exists_Hit  | MediumRun  | 15             | 2           | 10          |        46.48 ns |      0.199 ns |      0.292 ns |     0.06 |    0.00 |      - |         - |        0.00 |
| Exists_Miss | MediumRun  | 15             | 2           | 10          |        20.23 ns |      0.496 ns |      0.743 ns |     0.02 |    0.00 |      - |         - |        0.00 |
| Cleanup     | MediumRun  | 15             | 2           | 10          | 5,324,640.05 ns | 23,918.847 ns | 35,800.608 ns | 6,518.44 |  396.87 |      - |  209640 B |    1,455.83 |
